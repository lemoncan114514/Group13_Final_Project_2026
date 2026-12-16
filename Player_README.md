# BugOutbreak FPS — 武器與彈藥系統交接 README

> 交接版本：**7種固定槽位武器 + New Input System（v4）+ 彈藥同步修正（v5）**  
> 日期：2026-12-16  
> 範圍：程式、武器資料、拾取／補給Prefab；**不包含正式武器模型、美術、動畫製作**。

## 1. 功能摘要

本模組已實作以下功能，並在開發場景由負責組員實際測試：

- 鍵盤 **1～9** 選擇固定武器槽位（目前配置1～7，8～9保留）；未取得的武器無法切換。
- 滑鼠滾輪循環切換**已持有**的武器；使用Unity **New Input System**。
- 玩家開局持有球棒、手槍；拾取物可解鎖其他武器。
- 同時取得**殺蟲劑（4號武器）與打火機**後，自動合成並解鎖6號噴火槍；合成後保留殺蟲劑武器。
- 支援近戰、一般射擊、散彈、錐形噴火、化學藥劑投射物等不同攻擊方式。
- 每把槍有各自的**Magazine（彈匣現有彈量）**與**Reserve（備用彈藥）**；射擊消耗、R換彈、拾取彈藥與切槍後保留彈量均已完成測試。
- 補給物只要匹配**任一把已持有**的遠程武器，就可以領取並消失。

> **驗證範圍說明：**上述核心操作已由開發者回報正常；死亡時互動限制與跨場景還原建議由整合組於最終場景再驗收。README不是自動化測試報告。

## 2. 固定武器槽位

| 按鍵 | 武器 | 取得方式 | 類型／攻擊方式 | 彈種 |
|---|---|---|---|---|
| 1 | 球棒 Bat | 開局持有 | Melee，近戰 | — |
| 2 | 手槍 Pistol | 開局持有 | Gun，Hitscan | Bullet |
| 3 | 拖鞋 Slipper | 拾取`Pickup_Slipper` | Melee，較高近戰傷害 | — |
| 4 | 殺蟲劑 Insecticide | 拾取`Pickup_Insecticide` | Melee，較高近戰傷害；合成材料條件 | — |
| 5 | 散彈槍 Shotgun | 拾取`Pickup_Shotgun` | Gun，多彈丸散射 | Bullet |
| 6 | 噴火槍 Flamethrower | 殺蟲劑＋打火機自動合成 | Gun，FlameCone | Fire |
| 7 | 化學藥劑 Chemical | 拾取`Pickup_Chemical` | Gun，ChemicalProjectile／範圍傷害 | Chemical |
| 8～9 | 保留 | 尚無武器 | 空槽不切換 | — |

`PlayerAttack.currentWeapon`只有`Gun`與`Melee`，這是**攻擊類型**，不是七把武器的名稱。實際武器與槽位由`WeaponInventory.EquippedWeapon`、`SelectedSlot`管理（`SelectedSlot`為0-based；Inspector的Element 0是鍵盤1）。

## 3. 彈藥補給規則

| 補給Prefab | AmmoKind | 對應已持有武器 | 效果 |
|---|---|---|---|
| `Ammo_Bullet` | Bullet | 手槍、散彈槍 | 每把符合的武器都增加指定Reserve；持有任一把即可領取 |
| `Ammo_Fire` | Fire | 噴火槍 | 增加噴火槍Reserve |
| `Ammo_Chemical` | Chemical | 化學藥劑 | 增加化學藥劑Reserve |

- 舊`Ammo_Light`為測試遺留，近戰不使用；**不要放到正式關卡**。現有`WeaponData.AmmoKind`含`Light, Bullet, Fire, Chemical`，避免為了刪掉Light而任意重排Enum的序列化值。
- 補給增加的是**Reserve**，不是Magazine Capacity；例如`12 / 36`撿到Bullet +24後為`12 / 60`，按R換彈才把Reserve移進Magazine。
- Bullet同時持有手槍與散彈槍時，若補給量為24，**兩把各加24**（目前不是共用彈藥池，也不是平分24）。
- 對應武器未取得時，補給物不應被領取；`AmmoPickup`透過`WeaponInventory.AddAmmo()`回傳的匹配武器數量決定是否消失。
- **v5修正**：補給目前裝備的槍時，`WeaponInventory`會同步更新`PlayerAttack.rangedStorageAmmo`，避免在`LateUpdate()`被舊值覆蓋；UI優先讀取Inventory的Magazine／Reserve。
- 為相容先前Enum調整留下的資產，v5對`weaponId`為`pistol`、`shotgun`、`flamethrower`、`chemical`採用固定彈種映射；若Asset設定不一致會印出警告。交接時仍應將`.asset`的`Ammo Kind`設正確，**不要依賴永久的相容邏輯**。

## 4. 程式檔案與職責

| 檔案 | 職責 |
|---|---|
| `WeaponInventory.cs` | 9格武器槽、鍵盤／滾輪輸入、武器取得、彈藥同步、合成、狀態匯出與匯入 |
| `WeaponData.cs` | ScriptableObject武器配置：ID、固定槽位、攻擊參數、彈種、攻擊模式與可選外觀Prefab |
| `PlayerAttack.cs` | 現有近戰／射擊／換彈／Animator／音效／敵人傷害介面，增加各種射擊模式 |
| `WeaponPickup.cs` | 武器拾取Trigger與解鎖槽位 |
| `CraftMaterialPickup.cs` | 打火機拾取與合成條件登記 |
| `AmmoPickup.cs` | 彈藥拾取Trigger，依AmmoKind補充Reserve，成功後移除物件 |
| `ChemicalProjectile.cs` | 化學藥劑飛行投射物與範圍傷害 |
| `PlayerUI.cs` | 血量、當前武器Magazine／Reserve文字顯示 |
| `PlayerSceneTransfer.cs` | 跨場景保存／還原武器槽、彈藥、合成狀態；需整合測試 |
| `CreateSevenWeaponPrefabs.cs` | **Editor工具**：產生WeaponData／拾取Prefab、設定選取的Player初始Inventory |

**既有組員腳本須保留**：`PlayerHealth.cs`、`PlayerDeath.cs`、`PlayerInputScript.cs`以及其他敵人與音效相關腳本；本模組並非獨立可執行的Unity專案。

## 5. 原始專案依賴

- Unity的**Input System**套件（`UnityEngine.InputSystem`）。
- TextMeshPro（若使用`PlayerUI`）。
- `PlayerAttack`依賴既有`PlayerWeaponSFXManager`、`FinalDemo.Enemies.EnemyBase`、`DamageUtility`。
- `PlayerSceneTransfer`依賴原本的`PlayerHealth`與場景切換流程。
- Enemy／命中判定需要組內現有的Collider、Layer及敵人受傷實作。

**合併時不要直接覆蓋組員之後更新的共用檔案**，尤其`PlayerAttack.cs`、`PlayerUI.cs`、`PlayerSceneTransfer.cs`；請使用Git diff合併。

## 6. Unity安裝與Inspector設定

### 已有整合場景（建議）

1. 先備份場景、Player Prefab與目前可運作的程式，退出Play模式。
2. 確保每個C# class只有**一份**來源；使用**v4的New Input System修改**及**v5的WeaponInventory／PlayerUI／AmmoPickup修正**，不要用舊版v3覆蓋v5。
3. Player GameObject須掛有`PlayerAttack`、`WeaponInventory`、`PlayerHealth`及組內原有輸入／死亡元件。
4. `WeaponInventory → Slots`共9格，初始`Element 0 = Bat`、`Element 1 = Pistol`；其餘空格待拾取／合成。
5. `Weapon Catalog`包含7種WeaponData，`Flamethrower Recipe Result`指向`Flamethrower.asset`；`Starting Slot = 0`。
6. `WeaponInventory → Use Built In Input Actions = true`：程式會自建New Input System的數字鍵1～9與滑鼠滾輪InputActions。**不要再讓同一組按鍵由Player Input事件重複觸發**。
7. `Player Input`保留原本Movement／Look／Attack／Reload／Jump；取消舊版`SelectRanged`、`SelectMelee`的1、2切換綁定，避免繞過Inventory。
8. 場景Pickup須有對應腳本、`Collider.isTrigger = true`，並符合3D物理Trigger條件（通常拾取物上使用`isKinematic = true`的Rigidbody）；玩家必須碰到Trigger範圍。
9. 若`PlayerUI`不在Player階層內（例如獨立Canvas），於Inspector**手動指定**`PlayerHealth`、`PlayerAttack`、`WeaponInventory`與TMP文字欄位。

### 首次建立示範資產（只在新專案／備份後操作）

- `CreateSevenWeaponPrefabs.cs`放入`Assets/Editor/`。
- 執行 `Tools → BugOutbreak → 7 Weapons → Create Data and Pickups`：在`Assets/FPS7Weapons/Data/`與`Prefabs/`生成資產。
- 在Hierarchy選取含`PlayerAttack`的Player，執行 `Tools → BugOutbreak → 7 Weapons → Setup Selected Player Inventory`。

**警告：上述兩個Editor選單可能覆寫既有WeaponData參數及Player槽位配置。已經測試成功的正式場景不應重新執行；除非備份且確定需要重建。**

## 7. Prefab與資料配置

範例資產位置（以生成器預設路徑為例）：

```text
Assets/
├── FPS7Weapons/
│   ├── Data/
│   │   ├── Bat.asset
│   │   ├── Pistol.asset
│   │   ├── Slipper.asset
│   │   ├── Insecticide.asset
│   │   ├── Shotgun.asset
│   │   ├── Flamethrower.asset
│   │   └── Chemical.asset
│   └── Prefabs/
│       ├── Pickup_Slipper.prefab
│       ├── Pickup_Insecticide.prefab
│       ├── Pickup_Shotgun.prefab
│       ├── Pickup_Chemical.prefab
│       ├── Pickup_Lighter.prefab
│       ├── Ammo_Bullet.prefab
│       ├── Ammo_Fire.prefab
│       └── Ammo_Chemical.prefab
├── Scripts/Player/
│   ├── WeaponInventory.cs
│   ├── WeaponData.cs
│   ├── PlayerAttack.cs
│   ├── WeaponPickup.cs
│   ├── CraftMaterialPickup.cs
│   ├── AmmoPickup.cs
│   ├── ChemicalProjectile.cs
│   ├── PlayerUI.cs
│   └── PlayerSceneTransfer.cs
└── Editor/
    └── CreateSevenWeaponPrefabs.cs
```

路徑可能因組內實際整理而不同；**以專案中的資產引用為準**。所有`.asset`、`.prefab`、相關材質與`.meta`請一併提交Git，勿只傳`.cs`。

- **Prefab／GameObject名稱不影響拾取邏輯**，例如`Slipper`也可以；重點是`WeaponPickup.weapon`指定`Slipper.asset`、固定槽位為3。
- `WeaponData.weaponId`用於辨識、合成與跨場景儲存：既有ID（`bat`、`pistol`、`slipper`、`insecticide`、`shotgun`、`flamethrower`、`chemical`）**不要任意更名**。
- `AmmoPickup`依`Ammo Kind`決定補給對象，不需要特殊Tag；Prefab必須能觸發`OnTriggerEnter`。
- 正式第一人稱武器模型可放在`WeaponData.viewPrefab`，並指定`WeaponInventory.weaponMount`；這屬於後續美術整合。JPG／PNG可做UI圖示，不能取代可用的3D模型。

## 8. 給整合組的最後驗收清單

- [x] 初始1球棒、2手槍；3～7須先拾取或合成才可用。
- [x] 數字鍵切換與滑鼠滾輪正常；原先測試用`WeaponSwitchDebug`已不再是正式功能依賴。
- [x] 拾取3拖鞋、4殺蟲劑、5散彈槍、7化學藥劑可解鎖固定槽位。
- [x] 殺蟲劑＋打火機自動解鎖6號噴火槍。
- [x] 已回報各武器攻擊效果、彈藥消耗、換彈、Bullet／Fire／Chemical補給正常。
- [ ] 在組內**最終整合場景**複測死亡後禁止攻擊／切換／拾取。
- [ ] 若有跨場景流程，透過`PlayerSceneTransfer.LoadNextScene()`確認武器、Magazine、Reserve、合成狀態正確保留。
- [ ] 合併後Console無紅色編譯錯誤，刪除舊`CreateFPSDemo.cs`與不再需要的Debug腳本。
- [ ] 美術／動畫組配置外觀時，不破壞`PlayerAttack`、`WeaponInventory`與Prefab引用。

## 9. 已知設計限制與注意事項

1. **不含正式美術**：部分攻擊採基本Raycast、Overlap或球體投射物，視覺效果可後續替換。
2. **彈藥是每把武器獨立儲存**：Bullet補給會為手槍與散彈槍各加指定數量，不是共用Ammo Pool。
3. **合成是簡化版**：殺蟲劑不會被消耗、打火機只有是否取得的旗標；若要製作可重複合成、材料數量背包，需擴充ItemInventory／CraftingSystem。
4. **Enum序列化**：請勿直接刪除／重排`AmmoKind`，否則既有Unity資產的整數值可能對應錯誤。修改後需逐一確認`.asset`、Prefab Inspector。
5. **不得重複輸入**：使用`Use Built In Input Actions = true`時，不要再綁相同1～9及Scroll事件；保留Attack與Reload即可。
6. **可交付範圍**：本模組完成的是「武器管理／拾取／合成／補彈及可測試攻擊效果」，不包含敵人AI、地圖NavMesh、最終美術或完整遊戲的所有功能。

---

**建議交付方式**：直接提交目前已在Unity測試通過的完整專案變更（Scripts、WeaponData、Prefabs、Materials、`.meta`及必要Scene／Prefab引用），由組長以Git進行整合；不要用早期測試ZIP整包覆蓋最新版本。
