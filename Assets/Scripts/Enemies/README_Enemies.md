# 敵人模組說明 (Enemies)

## 檔案位置
| 類型 | 路徑 |
|---|---|
| 腳本 | `Assets/Scripts/Enemies/` |
| 材質 | `Assets/Materials/Enemies/` |
| Prefab | `Assets/Prefabs/Enemies/` |
| Animator Controller | `Assets/Prefabs/Enemies/Animations/EnemyAnimator.controller` |

所有腳本都在 namespace `FinalDemo.Enemies` 裡。

## 敵人一覽
| Prefab | 腳本 | 血量 | 移速 | 特性 |
|---|---|---|---|---|
| `Enemy_Grunt` 雜魚 | MeleeEnemy | 60 | 4.5 | 體型小(1.6m)、快、會被打出硬直。螞蟻式撲咬 |
| `Enemy_Minion` 小蟲 | MeleeEnemy | 20 | 8 | 很小(0.64m)、非常快、傷害很低(0.3)。成群騷擾用，也是魔王召喚的小蟲 |
| `Enemy_Brute` 普通 | MeleeEnemy | 250 | 2.5 | 體型大(3.2m)、慢、**不會被打斷**、有擊退。蓄力久的重撲 |
| `Enemy_Ranged` 遠程（噴酸蟲） | RangedEnemy | 60 | 4 | 射程 20m、每 0.5 秒射一發 (9 傷害)。目前 `meleeSwitchDistance = 0`，等於純遠程 |
| `Enemy_Toxic` **毒霧**（放屁蟲） | ToxicEnemy | 70 | 2.8 | **大範圍類型**：吐毒彈在地上製造毒霧、貼身時毒霧爆發、死亡留下毒霧。詳見下方 |
| `Enemy_Boss` **魔王**（巨角蟲后） | BossEnemy | 1200 | 3 → 3.9 | 4m 高、不會被打斷。重擊 / 衝鋒 / 召喚小蟲，半血狂暴加上毒液雨。詳見下方 |

數值都可以直接在 Prefab 的 Inspector 調整（上表是 2026-12-08 從 Prefab 讀出來的值）。

## 毒霧敵人：放屁蟲 Enemy_Toxic（`ToxicEnemy`）
自己幾乎不近身打人，而是在地上鋪毒霧逼玩家走位。所有毒霧都有**預警圈**，不會「看不到就中毒」。
```
玩家 > 9m（spitRange）           → 靠近
5m ~ 9m                           → 停下，吐毒彈（AttackType 1）
                                     蓄力 0.6s → 毒彈拋物線飛 0.9s，飛行期間落點出現閃爍預警圈
                                     → 落地變成毒霧：半徑 2.5m、持續 4s、每 0.5s 扣 4 血；冷卻 3.5s
< 5m（keepAwayDistance）          → 邊退邊吐（背後沒路就站著吐）
≤ 3m（burstTriggerDistance）       → 毒霧爆發（AttackType 2）
                                     原地蓄力 1.1s，同時腳下出現預警圈 → 半徑 4.5m、持續 3s、每 0.5s 扣 6 血；冷卻 7s
死亡                               → 原地留下毒霧（半徑 3m、預警 0.4s、持續 3s）
```
- `staggerOnHit` 預設關閉（不然玩家用槍連射就能讓它永遠放不出毒霧爆發）。
  如果打開，爆發蓄力被打斷時**還沒生效的預警圈會一起取消**，變成「打斷它就不用跑」的玩法。
- 落點有 0.8m 隨機偏移（`spitInaccuracy`），站著不動還是會被打到，但一直移動很容易閃掉。

## 魔王：巨角蟲后 Enemy_Boss（`BossEnemy`）
獨角仙 × 白蟻蟻后的混合種。`enablePatrol` 關閉，放在王房裡等玩家進入 22m 內。不會被硬直，也不會被追丟（loseTargetRange 80m）。

| 招式 | AttackType | 條件 | 內容 | 冷卻 |
|---|---|---|---|---|
| 重擊 Slam | 0 | 玩家在 4m 內 | 蓄力 0.8s → 前方 160° 扇形 4m，30 傷害 + 擊退 | 2.5s |
| 衝鋒 Charge | 3 | 玩家在 5 ~ 16m | 蓄力 1s 追蹤瞄準（最後 0.3s 鎖定方向）→ 以 18m/s 直線衝過玩家位置 3m。撞到玩家 25 傷害 + 擊退。**撞牆會暈眩 2s**（`IsStunned`），是玩家的輸出機會 | 6s |
| 召喚 Summon | 4 | 發現玩家 6s 後 | 咆哮 1s → 身邊生出 3 隻 `Enemy_Minion`（自己召喚的小蟲場上最多 6 隻） | 14s |
| 毒液雨 Rain | 2 | **只有第二階段** | 蓄力 0.8s → 往玩家附近丟 5 顆毒彈（第一顆一定在玩家腳下），各自預警 1 ~ 1.8s 後變毒霧（半徑 2.2m、4s、每 0.5s 扣 5） | 9s |

- 選招順序：狂暴咆哮 → 重擊（近身時）→ 召喚 → 毒液雨 → 衝鋒 → 都不能用就走向玩家。每兩招之間至少隔 `attackGap` 0.8s。
- **第二階段（血量 ≤ 50%）**：立刻咆哮召喚（多召 1 隻）、移速 ×1.3、所有冷卻 ×0.7、開始使用毒液雨。
  觸發 `onPhaseChanged(2)`，Animator 的 `Phase` 參數變成 2（可以換成狂暴的圖）。
- **死亡時會把自己召喚的小蟲一起殺掉**，所以 `LevelClearDoor`（算 `Enemies` Tag 數量）會正常開門。
- 事件：`onBossEngaged`（第一次發現玩家，可以用來顯示魔王血條 / 換 BGM）、`onPhaseChanged(int)`、
  以及共用的 `onHealthChanged(current, max)`。**魔王血條 UI 還沒有做**，綁這幾個事件就可以。
- 想讓第一階段也用毒液雨：勾 `rainInPhase1`。

## 美術特徵（給美術組）
目前新敵人用的是純色材質，以下是正式美術的設計方向。角色是 2D 圖放在 3D 場景（Billboard），所以**剪影和顏色要一眼能分辨**。

### 巨角蟲后 Enemy_Boss（獨角仙 × 白蟻蟻后）
實驗室爆炸後，獨角仙和白蟻蟻后融合成的變異體。場上的小蟲都是牠生的。
- **剪影**：一根超大的角（前）＋ 腫大的腹部（後）。這兩個特徵一定要有，才不會和巨甲蟲 `Enemy_Brute` 搞混。
- **前半身**：獨角仙。黑亮厚重的甲殼、粗壯的前腳。
- **後半身**：蟻后。半透明的巨大腹部，看得到裡面的蟲卵，發綠光。
- **體型**：遊戲中高 4m，是全部敵人裡最大的。
- **第二階段（血量 ≤ 50%）**：甲殼裂開，裂縫透出綠光，腹部破裂流出毒液。需要另一套圖，用 Animator 的 `Phase` = 2 切換。

| 動作 | 畫面表現 |
|---|---|
| 重擊 | 抬起大角和前腳 → 往下砸 |
| 衝鋒 | 壓低頭、角對準玩家 → 往前衝 |
| 撞牆暈眩 | 角卡在牆上、身體搖晃（要明顯，這是玩家的輸出機會） |
| 召喚 | 仰頭咆哮、腹部收縮 → 生出小蟲 |
| 毒液雨 | 腹部鼓起 → 往空中噴出綠色毒液 |

美術時間不夠的話：先畫獨角仙，再加上發綠光的大腹部。

### 放屁蟲 Enemy_Toxic（投彈甲蟲）
- **剪影**：身體小、腹部特別大。
- **配色**：橘紅色的頭和胸、深藍綠色的翅鞘、發綠光的腹部。
- **和噴酸蟲 `Enemy_Ranged` 區分**：噴酸蟲用嘴吐**黃色**的酸，放屁蟲用屁股噴**綠色**的毒氣。

| 動作 | 畫面表現 |
|---|---|
| 吐毒彈 | 翹起屁股 → 往玩家噴出毒彈 |
| 毒霧爆發 | 腹部脹大發亮（預警）→ 放出一大圈毒氣 |
| 死亡 | 腹部破掉，毒氣外洩 |

## 毒霧 PoisonZone / 毒彈 PoisonGlob（共用）
- `PoisonZone.prefab`：地上的半透明綠色圓盤（Cylinder），流程是 **預警（閃爍、不扣血）→ 生效（每 tickInterval 扣血）→ 淡出**。
  - 沒有 Collider、Tag 不是 `Enemies`：不會擋子彈、不會影響開門判定。
  - 不會傷害敵人。判定用 `Physics.OverlapCapsule`，打到的東西一樣走 `DamageUtility`（`IDamageable` / `TakeDamage`）。
  - 要換特效：在 Prefab 上放粒子系統、拖進 `activeEffect`；不要圓盤就把 `visual` 清空。
  - 程式生成：`PoisonZone.Spawn(prefab, 位置, 半徑, 預警秒數, 持續秒數, 每跳傷害, 擁有者)`。
- `PoisonGlob.prefab`：拋物線飛行的毒彈，**只有外觀**（沒有 Collider）。落點的毒霧在丟出去時就生成了，預警時間 = 飛行時間。

## 近戰攻擊：撲咬 → 後退（`MeleeAttack`）
雜魚、普通敵人的主攻擊，以及噴酸蟲的咬擊，都用同一套 `MeleeAttack` 設定：
```
玩家進入 range → 停下
[1 蓄力 Windup]   原地面向玩家 windup 秒
[2 撲咬 Lunge]    lungeDuration 秒內往前衝 lungeDistance（碰到玩家 contactDistance 就停），途中進入 hitReach + hitAngle 扇形就造成傷害（一次）
[3 後退 Retreat]  retreatDuration 秒內往後退 retreatDistance（面向不變）
[4 收招 Recovery] 停 recovery 秒 → 回去追擊，cooldown 到了再撲
```
`style` 改成 `Stationary` 就是原地攻擊（蓄力結束當下判定）。撲 / 退用 `NavMeshAgent.Move`，不會衝出 NavMesh。

| | 雜魚 | 普通 | 噴酸蟲咬擊 |
|---|---|---|---|
| 傷害 | 5 | 25 | 10 |
| 開始攻擊距離 range | 2.5 | 3.5 | 2.2 |
| 蓄力 | 0.3s | 0.6s | 0.25s |
| 撲 距離 / 時間 | 1.5m / 0.12s | 1.5m / 0.2s | 1.2m / 0.12s |
| 判定距離 / 角度 | 1.2m / 100° | 2.2m / 140° | 1.2m / 100° |
| 退 距離 / 時間 | 1.5m / 0.3s | 1.0m / 0.5s | 1.5m / 0.3s |
| 收招 | 0.25s | 0.6s | 0.3s |
| 冷卻 | 1.2s | 2.5s | 1.2s |
| 擊退 | - | 8 | - |

## 噴酸蟲（Enemy_Ranged）的距離切換
| 玩家距離 | 行為 | AttackType |
|---|---|---|
| > 10m（shootRange）或被牆擋住 | 靠近 | - |
| 3.5m ~ 10m | 停下射擊（蓄力 0.25s → 發射 8 傷害子彈 → 收招 0.2s，冷卻 1.5s） | 1 |
| ≤ 3.5m（meleeSwitchDistance） | 切到咬擊模式：靠近到 2.2m 後撲咬再後退 | 0 |

- 進入咬擊模式後，玩家要拉開到 3.5 × 1.3 = 4.55m 以上才會切回射擊（避免在邊界來回切換）。
- 關掉 `enableMelee` 就變回純遠程：玩家 < `retreatDistance` 時邊退邊射。

## 巡邏（三種敵人共用，`EnemyBase`）
沒發現玩家時，在**出生點**附近隨機走：
```
玩家在 detectionRange 外 → 巡邏：在出生點 patrolRadius 內隨機挑點 → 慢慢走過去 → 停一下 → 再挑下一個
玩家進入 detectionRange   → 恢復全速追擊
玩家跑出 loseTargetRange  → 放棄追擊，走回出生點附近繼續巡邏
```
| 欄位 | 預設 | 說明 |
|---|---|---|
| `enablePatrol` | 開 | 關掉就是原地站著 |
| `patrolRadius` | 6 m | 以出生點為中心的巡邏半徑（選取敵人時 Scene 視窗會畫藍色圓圈） |
| `patrolSpeedMultiplier` | 0.5 | 巡邏速度 = moveSpeed × 倍率 |
| `patrolWaitTime` | 1.5 ~ 3.5 秒 | 每走到一個點停下來的時間 |

- 巡邏中 `State = Patrol`，停下等待時 `State = Idle`。
- 巡邏速度較慢，`NormalizedSpeed` 大約會是 0.5，Blend Tree 可以用它分走路 / 跑步。
- 出生點 = 遊戲開始（Start）時的位置；用程式生成的敵人就是生成的位置。

## Prefab 結構（2.5D，2D 角色）
```
Enemy_Xxx            ← NavMeshAgent、CapsuleCollider、Rigidbody(Kinematic)、MeleeEnemy / RangedEnemy
 └ Model             ← Animator（EnemyAnimator.controller）
    └ Placeholder_Quad   ← 佔位用 Quad，之後換成 2D 角色（SpriteRenderer）
```
- 換角色：把 2D 角色放在 `Model` 底下、刪掉 `Placeholder_Quad`。Sprite 動畫錄在 `Model` 的 Animator 上。
- **敵人本體不會旋轉**（NavMeshAgent.updateRotation = false），2D 圖片會一直保持原本朝向。
  「面向」是程式內的 `FacingDirection`，攻擊扇形判定用它；畫面上要不要翻面，交給 `FacingRight` / `FaceX` / `FaceY` 這些動畫參數。
- Quad 預設面向 -Z（攝影機從 -Z 往 +Z 看時看得到正面）。如果攝影機會繞著場景轉，角色那邊需要另外加 Billboard。

## 放進場景
1. 地板等可走物件設為 **Navigation Static**，在 `Window > AI > Navigation` Bake NavMesh。
   - 想讓敵人跳上跳下：Bake 時調 `Jump Distance` / `Drop Height`，或手動放 **Off Mesh Link**。
2. 把 Prefab 拖進場景（要放在 NavMesh 上）。
3. 玩家物件的 Tag 設成 **`Players`**（找不到時會再找 `Player`），或直接把玩家拖到敵人的 `Target` 欄位。

## 與玩家組的介面
- **敵人打玩家**：先找玩家身上的 `IDamageable`，沒有的話用 `SendMessage("TakeDamage", float)`。
  所以玩家腳本只要有 `public void TakeDamage(float amount)` 就會收到傷害。
- **玩家打敵人**：
  ```csharp
  using FinalDemo.Enemies;
  other.GetComponentInParent<IDamageable>()?.TakeDamage(10f);
  ```
- 敵人死亡事件：`EnemyBase.AnyEnemyDied += e => { ... };`（static，給關卡/計分用），
  或在 Inspector 的 `onDeath` / `onHealthChanged(current, max)` 綁定（例如血條 UI）。

## Animator 參數
| 參數 | 類型 | 說明 |
|---|---|---|
| `Speed` | float | 目前移動速度 (m/s) |
| `NormalizedSpeed` | float | 速度 / moveSpeed (0~1)，做 Blend Tree 用 |
| `MoveX` / `MoveY` | float | 移動方向，畫面座標 (-1~1)。X = 往畫面右、Y = 往畫面深處。做 4/8 方向走路 Blend Tree |
| `FaceX` / `FaceY` | float | 面向方向，畫面座標 (-1~1)。做 4/8 方向待機 / 攻擊動畫 |
| `FacingRight` | bool | 是否面向畫面右邊。只做左右兩向的 2D 角色用這個翻面就好 |
| `IsGrounded` | bool | 是否在地面上 |
| `IsJumping` | bool | 是否正在跳躍 (穿越 Off-Mesh Link) |
| `IsAttacking` | bool | 是否正在攻擊（從蓄力開始到收招結束） |
| `AttackType` | int | 這次攻擊種類：**0 = 近戰（撲咬 / 重擊）**、**1 = 遠程（射擊 / 吐毒彈）**、**2 = 範圍（毒霧爆發 / 毒液雨）**、**3 = 衝鋒**、**4 = 召喚** |
| `AttackPhase` | int | 攻擊階段：0 無、**1 蓄力**、**2 撲咬 / 衝刺**、**3 後退**、**4 收招 / 暈眩**（射擊、吐毒、召喚只有 1 → 4） |
| `Phase` | int | 魔王階段 1 / 2（只有魔王會設定） |
| `IsDead` | bool | 是否死亡 |
| `Attack` | trigger | 開始一次攻擊（觸發前已設好 AttackType） |
| `Hit` | trigger | 受到傷害 |

`EnemyAnimator.controller` 已經建好 Idle / Move / **Attack_Melee** / **Attack_Ranged** / **Attack_Area** / **Attack_Charge** / **Attack_Summon** / Jump / Hit / Die 狀態和轉換
（`Attack` + `AttackType == 0~4` → 對應的 Attack_ 狀態；`IsAttacking` 變 false 回 Idle）。Area / Charge / Summon 三個狀態還沒有放動畫片段。
想把撲咬拆成「蓄力 / 撲 / 退」三段動畫，可以在 Attack_Melee 裡做 Sub-State Machine，用 `AttackPhase` 切換。

之後有 2D 動畫時，把 Clip 拖到對應狀態的 Motion 即可。
腳本用 `GetComponentInChildren<Animator>()` 找 Animator，所以 Animator 放在 `Model` 或更下層都可以（只能有一個）。
程式也可以直接讀：`boss.Phase`、`boss.IsStunned`、`boss.AliveSummons`、`enemy.IsAttacking`、`enemy.CurrentAttackType`、`enemy.CurrentAttackPhase`、`enemy.IsJumping`、`enemy.IsGrounded`、`enemy.FacingRight`、`enemy.FacingDirection`、`enemy.HealthPercent`。
近戰想讓傷害時間點跟動畫同步：勾選 `useAnimationEvent`，在攻擊動畫加 Animation Event 呼叫 `AnimEvent_AttackHit`。

## Tag / Layer
- 敵人本體 Tag = `Enemies`，子彈 Tag = `Enemies_Attack`。
- **所有物件 Layer 都維持 Default，沒有動 Collision Layer 設定**，留給組長之後設定。
- 子彈用 Trigger Collider + Kinematic Rigidbody 判定命中，所以 Layer 碰撞矩陣設好後會直接生效。

## 測試場景 `Assets/Scenes/Test_Enemies.unity`
40m × 40m 的空場地（四面牆 + 四根柱子），NavMesh 已烘焙。沒有加進 Build Settings，不影響正式遊戲。
按 Play 後用鍵盤操作（`EnemyTestArena`），左上角會顯示敵人的血量 / 招式 / 階段，以及玩家受到的傷害：

| 按鍵 | 功能 |
|---|---|
| T / B / G / H / Y / M | 生成 毒霧 / 魔王 / 雜魚 / 普通 / 遠程 / 小蟲 |
| P | 把所有敵人打到半血（快速看魔王第二階段） |
| K | 殺死全部敵人（會觸發死亡毒霧等效果） |
| C | 直接清空場上的敵人和毒霧，傷害統計歸零 |
| I | 無敵開 / 關（預設開：傷害照算，但馬上補滿） |
| N | 備用子彈補到 999 |
| L | 重新載入場景 |

`EnemyTestArena` 只給測試場景用，正式關卡不要放。
