using System;
using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
[DefaultExecutionOrder(100)]
[RequireComponent(typeof(PlayerAttack))]
public class WeaponInventory : MonoBehaviour
{
  [Serializable]
  public class Slot
  {
    public WeaponData weapon;
    [Min(0)] public int magazine;
    [Min(0)] public int reserve;
  }

  [Serializable]
  public class SlotSave
  {
    public string weaponId;
    public int magazine;
    public int reserve;
  }

  [Serializable]
  public class InventorySave
  {
    public int selectedSlot;
    public SlotSave[] slots;
    public bool collectedLighter;
    public bool collectedInsecticide;
  }

  [Header("Inventory")]
  [Tooltip("Exactly nine slots, 0 = keyboard 1.")]
  [SerializeField] private Slot[] slots = new Slot[9];
  [SerializeField, Range(0, 8)] private int startingSlot;
  [SerializeField] private WeaponData[] weaponCatalog;

  [Header("Flamethrower crafting")]
  [SerializeField] private WeaponData flamethrowerRecipeResult;
  [SerializeField] private bool collectedLighter;
  [SerializeField] private bool collectedInsecticide;

  [Header("FPS visual (optional)")]
  [SerializeField] private Transform weaponMount;

  [Header("New Input System - weapon switching")]
  [Tooltip("True: create and enable keyboard 1-9 / mouse wheel InputActions automatically. " +
    "False: only use externally wired PlayerInput Unity Events.")]
  [SerializeField] private bool useBuiltInInputActions = true;

  // These are real Unity Input System actions, not legacy Input.GetKeyDown polling.
  // Created in code so no changes to the team's .inputactions asset are required.
  private InputAction[] numberActions;
  private InputAction scrollAction;
  private int lastScrollFrame = -1;

  private PlayerAttack attack;
  private PlayerHealth health;
  private int selectedSlot = -1;
  private GameObject currentView;

  public int SelectedSlot => selectedSlot; // zero-based
  public Slot Equipped => selectedSlot >= 0 && selectedSlot < 9 ? slots[selectedSlot] : null;
  public WeaponData EquippedWeapon => Equipped != null ? Equipped.weapon : null;
  public Slot[] Slots => slots;
  public event Action Changed;

  private void Awake()
  {
    attack = GetComponent<PlayerAttack>();
    health = GetComponent<PlayerHealth>();
    if (slots == null || slots.Length != 9)
    {
      Slot[] prior = slots;
      slots = new Slot[9];
      if (prior != null) Array.Copy(prior, slots, Mathf.Min(prior.Length, 9));
    }
    for (int i = 0; i < 9; i++)
      if (slots[i] == null) slots[i] = new Slot();
    // Existing Inspector weapons can be configured in slots. Do not silently
    // invent weapons when empty: game designer must assign WeaponData assets.

  }

  private void OnEnable()
  {
    if (!useBuiltInInputActions) return;
    EnsureInputActions();
    foreach (InputAction action in numberActions)
      action.Enable();
    scrollAction.Enable();
  }

  private void OnDisable()
  {
    if (numberActions != null)
      foreach (InputAction action in numberActions)
        action.Disable();
    if (scrollAction != null) scrollAction.Disable();
  }

  private void OnDestroy()
  {
    if (numberActions != null)
    {
      foreach (InputAction action in numberActions)
        action.Dispose();
      numberActions = null;
    }
    if (scrollAction != null)
    {
      scrollAction.Dispose();
      scrollAction = null;
    }
  }

  private void EnsureInputActions()
  {
    if (numberActions != null) return;
    numberActions = new InputAction[9];
    for (int i = 0; i < numberActions.Length; i++)
    {
      int oneBasedSlot = i + 1;
      InputAction action = new InputAction(
        "WeaponSlot" + oneBasedSlot,
        InputActionType.Button,
        "<Keyboard>/" + oneBasedSlot);
      action.performed += context => SelectSlot(oneBasedSlot);
      numberActions[i] = action;
    }

    scrollAction = new InputAction(
      "WeaponScroll", InputActionType.Value, "<Mouse>/scroll");
    scrollAction.performed += context =>
    {
      // Wheel can fire more than once per frame on some systems.
      // Ignore duplicate dispatch in the same rendered frame.
      if (lastScrollFrame == Time.frameCount) return;
      Vector2 delta = context.ReadValue<Vector2>();
      if (Mathf.Abs(delta.y) < 0.01f) return;
      lastScrollFrame = Time.frameCount;
      ScrollWeapons(delta.y);
    };
  }

  private void Start()
  {
    if (selectedSlot < 0)
    {
      if (!SelectSlot(startingSlot + 1)) SelectFirstAvailable();
      if (selectedSlot < 0) attack.enabled = false;
    }
  }

  private void LateUpdate()
  {
    // PlayerAttack executes reloading in Update. Capture current magazine and reserve
    // after that so switching and scene saves never restore stale ammo.
    SaveActiveAmmo();
  }

  public bool SelectSlot(int oneBased)
  {
    if (health != null && health.IsDead) return false;
    int index = oneBased - 1;
    if (index < 0 || index >= 9 || slots[index].weapon == null) return false;
    if (index == selectedSlot) return true;
    SaveActiveAmmo();
    selectedSlot = index;
    ApplySelected();
    return true;
  }

  public bool ScrollWeapons(float scroll)
  {
    if (Mathf.Approximately(scroll, 0f)) return false;
    int dir = scroll > 0 ? 1 : -1;
    int start = selectedSlot < 0 ? (dir > 0 ? -1 : 0) : selectedSlot;
    for (int n = 1; n <= 9; n++)
    {
      int index = (start + dir * n + 90) % 9;
      if (slots[index].weapon != null) return SelectSlot(index + 1);
    }
    return false;
  }

  public bool NextWeapon() => ScrollWeapons(1);
  public bool PreviousWeapon() => ScrollWeapons(-1);

  public bool AddWeapon(WeaponData weapon, int preferredSlot = -1)
  {
    if (weapon == null) return false;
    for (int i = 0; i < 9; i++)
      if (slots[i].weapon == weapon || (slots[i].weapon != null &&
          slots[i].weapon.weaponId == weapon.weaponId))
      {
        // A duplicate gives reserve ammo, rather than replacing loaded magazine.
        if (weapon.weaponType == PlayerAttack.WeaponType.Gun)
          AddAmmo(weapon.ammoKind, weapon.startingReserve);
        return true;
      }

    // Fixed-key design: each weapon has a permanent 1..9 assignment.
    // A pickup cannot silently move a weapon to another key.
    int index = weapon.fixedSlot - 1;
    if (index < 0 || index >= 9) return false;
    if (preferredSlot >= 1 && preferredSlot <= 9 && preferredSlot != weapon.fixedSlot)
      Debug.LogWarning("WeaponPickup slot override ignored: WeaponData.fixedSlot is authoritative.", this);
    if (slots[index].weapon != null) return false;

    slots[index].weapon = weapon;
    slots[index].magazine = weapon.weaponType == PlayerAttack.WeaponType.Gun
      ? weapon.magazineCapacity : 0;
    slots[index].reserve = weapon.weaponType == PlayerAttack.WeaponType.Gun
      ? weapon.startingReserve : 0;
    if (selectedSlot < 0) SelectSlot(index + 1);
    if (weapon.weaponId == "insecticide")
      CollectCraftIngredient(CraftIngredient.Insecticide);
    Changed?.Invoke();
    return true;
  }

  public enum CraftIngredient { Insecticide, Lighter }
  public bool HasLighter => collectedLighter;
  public bool HasInsecticide => collectedInsecticide;

  public bool CollectCraftIngredient(CraftIngredient ingredient)
  {
    if (health != null && health.IsDead) return false;
    bool wasCollected = ingredient == CraftIngredient.Lighter ? collectedLighter : collectedInsecticide;
    if (wasCollected) return false;
    if (ingredient == CraftIngredient.Lighter) collectedLighter = true;
    else collectedInsecticide = true;
    TryCraftFlamethrower();
    Changed?.Invoke();
    return true;
  }

  private void TryCraftFlamethrower()
  {
    if (!collectedLighter || !collectedInsecticide || flamethrowerRecipeResult == null) return;
    if (slots[5].weapon != null) return;
    if (flamethrowerRecipeResult.fixedSlot != 6) return;
    // Ingredients represent acquired recipe knowledge. The insecticide
    // melee weapon in slot 4 is retained after the automatic craft.
    if (AddWeapon(flamethrowerRecipeResult))
      Debug.Log("Crafted flamethrower: slot 6 unlocked!", this);
  }

  // Explicit canonical mapping for the seven fixed-slot weapons. This also
  // protects existing .asset values from an older serialized AmmoKind enum.
  // Custom/new weapons continue to use their WeaponData.ammoKind property.
  private static WeaponData.AmmoKind ResolveAmmoKind(WeaponData weapon)
  {
    switch (weapon.weaponId)
    {
      case "pistol":
      case "shotgun":
        return WeaponData.AmmoKind.Bullet;
      case "flamethrower":
        return WeaponData.AmmoKind.Fire;
      case "chemical":
        return WeaponData.AmmoKind.Chemical;
      default:
        return weapon.ammoKind;
    }
  }

  // Adds 'amount' to each owned ranged weapon with a matching ammo kind.
  // Returns how many weapons received ammo (not the number of rounds).
  // The currently equipped gun's live PlayerAttack reserve MUST be updated
  // immediately; otherwise LateUpdate/SelectSlot saves its stale old value.
  public int AddAmmo(WeaponData.AmmoKind kind, int amount)
  {
    if (amount <= 0) return 0;
    if (health != null && health.IsDead) return 0;

    SaveActiveAmmo();
    int changed = 0;
    for (int i = 0; i < slots.Length; i++)
    {
      Slot slot = slots[i];
      if (slot == null || slot.weapon == null ||
          slot.weapon.weaponType != PlayerAttack.WeaponType.Gun)
        continue;

      WeaponData.AmmoKind effectiveKind = ResolveAmmoKind(slot.weapon);
      if (effectiveKind != slot.weapon.ammoKind)
      {
        Debug.LogWarning(
          $"WeaponData '{slot.weapon.name}' has Ammo Kind " +
          $"{slot.weapon.ammoKind}, but weaponId '{slot.weapon.weaponId}' " +
          $"requires {effectiveKind}. Fix the .asset in the Inspector.", this);
      }
      if (effectiveKind != kind) continue;

      int before = slot.reserve;
      slot.reserve = before > int.MaxValue - amount
        ? int.MaxValue
        : before + amount;
      if (slot.reserve == before) continue;

      // Keep the attack component and inventory synchronized for active gun.
      if (i == selectedSlot && attack != null)
        attack.rangedStorageAmmo = slot.reserve;

      Debug.Log(
        $"Ammo added: slot {i + 1} {slot.weapon.weaponId}, " +
        $"{kind}, reserve {before} -> {slot.reserve} (+{slot.reserve - before})",
        this);
      changed++;
    }

    if (changed == 0)
      Debug.LogWarning(
        $"No owned ranged weapon matches Ammo Kind {kind}; " +
        "verify the slot is unlocked and WeaponData.weaponId / ammoKind.", this);
    else
      Changed?.Invoke();
    return changed;
  }

  private void SelectFirstAvailable()
  {
    for (int i = 0; i < 9; i++)
      if (slots[i].weapon != null) { SelectSlot(i + 1); return; }
  }

  private void SaveActiveAmmo()
  {
    if (attack == null || selectedSlot < 0 || EquippedWeapon == null ||
        EquippedWeapon.weaponType != PlayerAttack.WeaponType.Gun) return;
    slots[selectedSlot].magazine = attack.rangedCurrentAmmo;
    slots[selectedSlot].reserve = attack.rangedStorageAmmo;
  }

  private void ApplySelected()
  {
    Slot slot = Equipped;
    if (slot == null || slot.weapon == null) return;
    WeaponData data = slot.weapon;
    attack.enabled = true;
    attack.CancelActionsForWeaponSwitch();
    if (data.weaponType == PlayerAttack.WeaponType.Gun)
    {
      attack.rangedWeaponChange(data.damage, data.range, data.automatic,
        data.cooldownMs, data.magazineCapacity, data.reloadMs, data.animationSkin,
        slot.magazine, slot.reserve);
    }
    else
    {
      attack.meleeWeaponChange(data.damage, data.range, data.meleeAngle,
        data.cooldownMs, data.animationSkin, data.meleeHeightTolerance);
    }
    attack.SetWeapon(data.weaponType);
    attack.SetEquippedWeaponData(data);
    if (currentView != null) Destroy(currentView);
    currentView = data.viewPrefab != null && weaponMount != null
      ? Instantiate(data.viewPrefab, weaponMount, false) : null;
    Changed?.Invoke();
  }

  public InventorySave ExportState()
  {
    SaveActiveAmmo();
    InventorySave state = new InventorySave { selectedSlot = selectedSlot, slots = new SlotSave[9],
      collectedLighter = collectedLighter, collectedInsecticide = collectedInsecticide };
    for (int i = 0; i < 9; i++)
      state.slots[i] = new SlotSave {
        weaponId = slots[i].weapon != null ? slots[i].weapon.weaponId : "",
        magazine = slots[i].magazine,
        reserve = slots[i].reserve
      };
    return state;
  }

  public void ImportState(InventorySave state)
  {
    if (state == null || state.slots == null) return;
    SaveActiveAmmo();
    // Keep a snapshot of old weapons as a fallback lookup when the catalog is empty.
    Slot[] previousSlots = (Slot[])slots.Clone();
    for (int i = 0; i < 9; i++)
    {
      SlotSave entry = i < state.slots.Length ? state.slots[i] : null;
      slots[i] = new Slot();
      if (entry == null || string.IsNullOrEmpty(entry.weaponId)) continue;
      WeaponData data = FindWeapon(entry.weaponId, previousSlots);
      if (data == null)
      {
        Debug.LogWarning("WeaponInventory: missing catalog weapon '" + entry.weaponId + "'.", this);
        continue;
      }
      slots[i].weapon = data;
      slots[i].magazine = Mathf.Clamp(entry.magazine, 0, data.magazineCapacity);
      slots[i].reserve = Mathf.Max(0, entry.reserve);
    }
    collectedLighter = state.collectedLighter;
    collectedInsecticide = state.collectedInsecticide;
    selectedSlot = -1;
    if (state.selectedSlot >= 0 && state.selectedSlot < 9 && slots[state.selectedSlot].weapon != null)
      SelectSlot(state.selectedSlot + 1);
    else SelectFirstAvailable();
    TryCraftFlamethrower();
    Changed?.Invoke();
  }

  private WeaponData FindWeapon(string id, Slot[] previousSlots)
  {
    if (weaponCatalog != null)
      foreach (WeaponData data in weaponCatalog)
        if (data != null && data.weaponId == id) return data;
    if (previousSlots != null)
      foreach (Slot slot in previousSlots)
        if (slot != null && slot.weapon != null && slot.weapon.weaponId == id)
          return slot.weapon;
    return null;
  }

  // Unity PlayerInput, Behavior = Invoke Unity Events (New Input System).
  // Number buttons: create nine distinct Button actions, bind to these methods.
  public void OnWeapon1(InputAction.CallbackContext context) { if (context.performed) SelectSlot(1); }
  public void OnWeapon2(InputAction.CallbackContext context) { if (context.performed) SelectSlot(2); }
  public void OnWeapon3(InputAction.CallbackContext context) { if (context.performed) SelectSlot(3); }
  public void OnWeapon4(InputAction.CallbackContext context) { if (context.performed) SelectSlot(4); }
  public void OnWeapon5(InputAction.CallbackContext context) { if (context.performed) SelectSlot(5); }
  public void OnWeapon6(InputAction.CallbackContext context) { if (context.performed) SelectSlot(6); }
  public void OnWeapon7(InputAction.CallbackContext context) { if (context.performed) SelectSlot(7); }
  public void OnWeapon8(InputAction.CallbackContext context) { if (context.performed) SelectSlot(8); }
  public void OnWeapon9(InputAction.CallbackContext context) { if (context.performed) SelectSlot(9); }
  public void OnWeaponScroll(InputAction.CallbackContext context)
  {
    if (!context.performed) return;
    if (context.valueType == typeof(Vector2)) ScrollWeapons(context.ReadValue<Vector2>().y);
    else if (context.valueType == typeof(float)) ScrollWeapons(context.ReadValue<float>());
  }
}
