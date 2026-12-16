using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerAttack))]
public class WeaponInventory : MonoBehaviour
{
    public const int SlotCount = WeaponDefinition.SlotCount;
    public const int InfiniteReserve = 999;

    private static readonly int AmmoTypeCount = Enum.GetValues(typeof(AmmoType)).Length;

    [Serializable]
    public struct AmmoAmount
    {
        public AmmoType type;
        [Min(0)] public int amount;

        public AmmoAmount(AmmoType type, int amount)
        {
            this.type = type;
            this.amount = amount;
        }
    }

    [Serializable]
    public class WeaponSlot
    {
        public WeaponDefinition definition;
        public int magazine;

        public bool IsEmpty => definition == null;
    }

    public class State
    {
        public WeaponDefinition[] definitions;
        public int[] magazines;
        public int[] reserves;
        public int currentSlot;
    }

    [Header("Starting Loadout")]
    public WeaponDefinition[] startingWeapons = new WeaponDefinition[0];
    [Range(1, SlotCount)] public int startingSlot = 2;
    public AmmoAmount[] startingAmmo =
    {
        new AmmoAmount(AmmoType.Pistol, 48),
    };
    public AmmoAmount[] maxAmmo =
    {
        new AmmoAmount(AmmoType.Pistol, 120),
        new AmmoAmount(AmmoType.SMG, 240),
        new AmmoAmount(AmmoType.Shell, 40),
        new AmmoAmount(AmmoType.Rifle, 90),
    };

    [Header("Switching")]
    public bool wrapAround = true;
    public bool invertScroll = false;
    [Min(0f)] public float scrollCooldown = 0.08f;

    [Header("Events")]
    public UnityEvent<WeaponDefinition> onWeaponEquipped = new UnityEvent<WeaponDefinition>();
    public UnityEvent<WeaponDefinition> onWeaponAdded = new UnityEvent<WeaponDefinition>();
    public UnityEvent<AmmoType, int> onAmmoAdded = new UnityEvent<AmmoType, int>();

    private readonly WeaponSlot[] slots = new WeaponSlot[SlotCount];
    private int[] reserves;
    private int currentSlot = -1;
    private bool initialized;
    private float nextScrollTime;
    private PlayerAttack attack;

    public int CurrentSlotIndex => currentSlot;
    public int CurrentSlotNumber => currentSlot + 1;
    public WeaponDefinition CurrentWeapon => IsValidSlot(currentSlot) ? slots[currentSlot].definition : null;

    private void Awake()
    {
        attack = GetComponent<PlayerAttack>();
        EnsureStorage();
    }

    private void Start()
    {
        if (!initialized)
            InitializeLoadout();
    }

    private void EnsureStorage()
    {
        for (int i = 0; i < SlotCount; i++)
        {
            if (slots[i] == null)
                slots[i] = new WeaponSlot();
        }

        if (reserves == null || reserves.Length != AmmoTypeCount)
            reserves = new int[AmmoTypeCount];
    }

    public void InitializeLoadout()
    {
        EnsureStorage();

        for (int i = 0; i < SlotCount; i++)
        {
            slots[i].definition = null;
            slots[i].magazine = 0;
        }

        Array.Clear(reserves, 0, reserves.Length);
        currentSlot = -1;

        if (startingAmmo != null)
        {
            foreach (AmmoAmount ammo in startingAmmo)
            {
                if (ammo.type != AmmoType.None)
                    reserves[(int)ammo.type] = Mathf.Clamp(ammo.amount, 0, GetMaxAmmo(ammo.type));
            }
        }

        if (startingWeapons != null)
        {
            foreach (WeaponDefinition def in startingWeapons)
            {
                if (def == null)
                    continue;

                WeaponSlot slot = slots[def.SlotIndex];
                slot.definition = def;
                slot.magazine = def.IsMelee ? 0 : def.magazineSize;
            }
        }

        initialized = true;

        if (!Equip(startingSlot - 1, true))
            EquipFirstAvailable();
    }

    public void OnSelectWeapon(InputAction.CallbackContext context)
    {
        if (!context.performed || !CanSwitch())
            return;

        int index = SlotFromControl(context.control);
        if (index >= 0)
            Equip(index);
    }

    public void OnScrollWeapon(InputAction.CallbackContext context)
    {
        if (!context.performed || !CanSwitch())
            return;

        float value = context.valueType == typeof(Vector2)
            ? context.ReadValue<Vector2>().y
            : context.ReadValue<float>();

        Scroll(value);
    }

    public void OnNextWeapon(InputAction.CallbackContext context)
    {
        if (context.performed && CanSwitch())
            SelectNext();
    }

    public void OnPreviousWeapon(InputAction.CallbackContext context)
    {
        if (context.performed && CanSwitch())
            SelectPrevious();
    }

    public void OnSelectSlot1(InputAction.CallbackContext context) => SelectFromContext(context, 0);
    public void OnSelectSlot2(InputAction.CallbackContext context) => SelectFromContext(context, 1);
    public void OnSelectSlot3(InputAction.CallbackContext context) => SelectFromContext(context, 2);
    public void OnSelectSlot4(InputAction.CallbackContext context) => SelectFromContext(context, 3);
    public void OnSelectSlot5(InputAction.CallbackContext context) => SelectFromContext(context, 4);
    public void OnSelectSlot6(InputAction.CallbackContext context) => SelectFromContext(context, 5);
    public void OnSelectSlot7(InputAction.CallbackContext context) => SelectFromContext(context, 6);
    public void OnSelectSlot8(InputAction.CallbackContext context) => SelectFromContext(context, 7);
    public void OnSelectSlot9(InputAction.CallbackContext context) => SelectFromContext(context, 8);

    private void SelectFromContext(InputAction.CallbackContext context, int index)
    {
        if (context.performed && CanSwitch())
            Equip(index);
    }

    private bool CanSwitch()
    {
        return isActiveAndEnabled && attack != null && attack.isActiveAndEnabled;
    }

    private static int SlotFromControl(InputControl control)
    {
        if (control is KeyControl key)
        {
            if (key.keyCode >= Key.Digit1 && key.keyCode <= Key.Digit9)
                return key.keyCode - Key.Digit1;

            if (key.keyCode >= Key.Numpad1 && key.keyCode <= Key.Numpad9)
                return key.keyCode - Key.Numpad1;
        }

        if (control != null && !string.IsNullOrEmpty(control.name))
        {
            char last = control.name[control.name.Length - 1];
            if (last >= '1' && last <= '9')
                return last - '1';
        }

        return -1;
    }

    public bool SelectSlot(int slotNumber)
    {
        return CanSwitch() && Equip(slotNumber - 1);
    }

    public void Scroll(float delta)
    {
        if (Mathf.Abs(delta) < 0.01f || Time.unscaledTime < nextScrollTime)
            return;

        nextScrollTime = Time.unscaledTime + scrollCooldown;

        int direction = delta > 0f ? -1 : 1;
        if (invertScroll)
            direction = -direction;

        Cycle(direction);
    }

    public bool SelectNext() => Cycle(1);

    public bool SelectPrevious() => Cycle(-1);

    public bool Cycle(int direction)
    {
        if (direction == 0)
            return false;

        int start = IsValidSlot(currentSlot) ? currentSlot : (direction > 0 ? -1 : SlotCount);

        for (int step = 1; step <= SlotCount; step++)
        {
            int index = start + step * Math.Sign(direction);

            if (wrapAround)
                index = (index % SlotCount + SlotCount) % SlotCount;
            else if (!IsValidSlot(index))
                return false;

            if (index != currentSlot && !slots[index].IsEmpty)
                return Equip(index);
        }

        return false;
    }

    public bool Equip(int index, bool force = false)
    {
        EnsureStorage();

        if (!IsValidSlot(index) || slots[index].IsEmpty)
            return false;

        if (index == currentSlot && !force)
            return false;

        StoreActiveState();
        currentSlot = index;
        ApplyToAttack(slots[index]);
        onWeaponEquipped.Invoke(slots[index].definition);
        return true;
    }

    public bool EquipFirstAvailable()
    {
        for (int i = 0; i < SlotCount; i++)
        {
            if (Equip(i, true))
                return true;
        }

        return false;
    }

    public bool AddWeapon(WeaponDefinition def, int magazine = -1, bool equip = false)
    {
        if (def == null)
            return false;

        EnsureStorage();

        if (!initialized)
            InitializeLoadout();

        int index = def.SlotIndex;
        WeaponSlot slot = slots[index];

        if (slot.definition == def)
            return false;

        if (index == currentSlot)
            StoreActiveState();

        slot.definition = def;
        slot.magazine = def.IsMelee ? 0 : (magazine < 0 ? def.magazineSize : Mathf.Clamp(magazine, 0, def.magazineSize));
        onWeaponAdded.Invoke(def);

        if (equip || !IsValidSlot(currentSlot))
            Equip(index, true);
        else if (index == currentSlot)
            ApplyToAttack(slot);

        return true;
    }

    public bool HasWeapon(WeaponDefinition def)
    {
        return def != null && slots[def.SlotIndex] != null && slots[def.SlotIndex].definition == def;
    }

    public WeaponDefinition GetWeapon(int index)
    {
        return IsValidSlot(index) && slots[index] != null ? slots[index].definition : null;
    }

    public int GetMagazine(int index)
    {
        if (!IsValidSlot(index) || slots[index] == null || slots[index].IsEmpty)
            return 0;

        if (index == currentSlot && !slots[index].definition.IsMelee)
            return attack.rangedCurrentAmmo;

        return slots[index].magazine;
    }

    public int AddAmmo(AmmoType type, int amount)
    {
        if (type == AmmoType.None || amount <= 0)
            return 0;

        EnsureStorage();

        int current = GetReserve(type);
        int accepted = Mathf.Min(amount, Mathf.Max(0, GetMaxAmmo(type) - current));

        if (accepted <= 0)
            return 0;

        SetReserve(type, current + accepted);
        onAmmoAdded.Invoke(type, accepted);
        return accepted;
    }

    public int GetReserve(AmmoType type)
    {
        if (type == AmmoType.None)
            return InfiniteReserve;

        EnsureStorage();

        if (ActiveUses(type))
            return attack.rangedStorageAmmo;

        return reserves[(int)type];
    }

    public void SetReserve(AmmoType type, int value)
    {
        if (type == AmmoType.None)
            return;

        EnsureStorage();

        value = Mathf.Clamp(value, 0, GetMaxAmmo(type));
        reserves[(int)type] = value;

        if (ActiveUses(type))
            attack.rangedStorageAmmo = value;
    }

    public int GetMaxAmmo(AmmoType type)
    {
        if (maxAmmo != null)
        {
            foreach (AmmoAmount entry in maxAmmo)
            {
                if (entry.type == type)
                    return entry.amount;
            }
        }

        return InfiniteReserve;
    }

    public bool CanAcceptAmmo(AmmoType type)
    {
        return type != AmmoType.None && GetReserve(type) < GetMaxAmmo(type);
    }

    public State CaptureState()
    {
        EnsureStorage();
        StoreActiveState();

        State state = new State
        {
            definitions = new WeaponDefinition[SlotCount],
            magazines = new int[SlotCount],
            reserves = (int[])reserves.Clone(),
            currentSlot = currentSlot,
        };

        for (int i = 0; i < SlotCount; i++)
        {
            state.definitions[i] = slots[i].definition;
            state.magazines[i] = slots[i].magazine;
        }

        return state;
    }

    public void ApplyState(State state)
    {
        if (state == null)
            return;

        EnsureStorage();

        for (int i = 0; i < SlotCount; i++)
        {
            bool hasData = state.definitions != null && i < state.definitions.Length;
            slots[i].definition = hasData ? state.definitions[i] : null;
            slots[i].magazine = state.magazines != null && i < state.magazines.Length ? state.magazines[i] : 0;
        }

        Array.Clear(reserves, 0, reserves.Length);

        if (state.reserves != null)
            Array.Copy(state.reserves, reserves, Mathf.Min(reserves.Length, state.reserves.Length));

        initialized = true;
        currentSlot = -1;

        if (!Equip(state.currentSlot, true))
            EquipFirstAvailable();
    }

    private static bool IsValidSlot(int index)
    {
        return index >= 0 && index < SlotCount;
    }

    private bool ActiveUses(AmmoType type)
    {
        WeaponDefinition active = CurrentWeapon;
        return active != null && active.UsesAmmo && active.ammoType == type &&
               attack != null && attack.currentWeapon == PlayerAttack.WeaponType.Gun;
    }

    private void StoreActiveState()
    {
        if (!IsValidSlot(currentSlot) || attack == null)
            return;

        WeaponSlot slot = slots[currentSlot];
        if (slot.IsEmpty || slot.definition.IsMelee)
            return;

        slot.magazine = Mathf.Clamp(attack.rangedCurrentAmmo, 0, slot.definition.magazineSize);

        if (slot.definition.UsesAmmo)
            reserves[(int)slot.definition.ammoType] = Mathf.Max(0, attack.rangedStorageAmmo);
    }

    private void ApplyToAttack(WeaponSlot slot)
    {
        WeaponDefinition def = slot.definition;

        if (def.IsMelee)
        {
            attack.meleeWeaponChange(
                def.meleeDamage,
                def.meleeRange,
                def.meleeAngle,
                def.meleeCooldown,
                def.skin,
                def.meleeHeightTolerance
            );
            attack.SetWeapon(PlayerAttack.WeaponType.Melee);
            return;
        }

        int storage = def.UsesAmmo ? reserves[(int)def.ammoType] : InfiniteReserve;

        attack.rangedWeaponChange(
            def.rangedDamage,
            def.rangedRange,
            def.rangedIsAuto,
            def.rangedCooldown,
            def.magazineSize,
            def.reloadTime,
            def.skin,
            slot.magazine,
            storage
        );
        attack.SetWeapon(PlayerAttack.WeaponType.Gun);
    }
}
