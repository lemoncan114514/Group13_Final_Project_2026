# 敵人模組說明 (Enemies)

## 檔案位置
| 類型 | 路徑 |
|---|---|
| 腳本 | `Assets/Scripts/Enemies/` |
| 材質 | `Assets/Materials/Enemies/` |
| Prefab | `Assets/Prefabs/Enemies/` |
| Animator Controller | `Assets/Prefabs/Enemies/Animations/EnemyAnimator.controller` |

所有腳本都在 namespace `FinalDemo.Enemies` 裡。

## 三種敵人
| Prefab | 腳本 | 血量 | 移速 | 特性 |
|---|---|---|---|---|
| `Enemy_Grunt` 雜魚 | MeleeEnemy | 30 | 4.5 | 體型小(1.6m)、快、會被打出硬直。螞蟻式撲咬 |
| `Enemy_Brute` 普通 | MeleeEnemy | 150 | 2.5 | 體型大(3.2m)、慢、**不會被打斷**、有擊退。蓄力久的重撲 |
| `Enemy_Ranged` 遠程（蜘蛛） | RangedEnemy | 40 | 3.5 | 中距離射擊，玩家靠近改用咬擊 |

數值都可以直接在 Prefab 的 Inspector 調整。

## 近戰攻擊：撲咬 → 後退（`MeleeAttack`）
雜魚、普通敵人的主攻擊，以及蜘蛛的咬擊，都用同一套 `MeleeAttack` 設定：
```
玩家進入 range → 停下
[1 蓄力 Windup]   原地面向玩家 windup 秒
[2 撲咬 Lunge]    lungeDuration 秒內往前衝 lungeDistance（碰到玩家 contactDistance 就停），途中進入 hitReach + hitAngle 扇形就造成傷害（一次）
[3 後退 Retreat]  retreatDuration 秒內往後退 retreatDistance（面向不變）
[4 收招 Recovery] 停 recovery 秒 → 回去追擊，cooldown 到了再撲
```
`style` 改成 `Stationary` 就是原地攻擊（蓄力結束當下判定）。撲 / 退用 `NavMeshAgent.Move`，不會衝出 NavMesh。

| | 雜魚 | 普通 | 蜘蛛咬擊 |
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

## 蜘蛛（Enemy_Ranged）的距離切換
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
| `AttackType` | int | 這次攻擊種類：**0 = 近戰（撲咬）**、**1 = 遠程（射擊）** |
| `AttackPhase` | int | 攻擊階段：0 無、**1 蓄力**、**2 撲咬**、**3 後退**、**4 收招**（射擊只有 1 → 4） |
| `IsDead` | bool | 是否死亡 |
| `Attack` | trigger | 開始一次攻擊（觸發前已設好 AttackType） |
| `Hit` | trigger | 受到傷害 |

`EnemyAnimator.controller` 已經建好 Idle / Move / **Attack_Melee** / **Attack_Ranged** / Jump / Hit / Die 狀態和轉換
（`Attack` + `AttackType == 0` → Attack_Melee、`AttackType == 1` → Attack_Ranged；`IsAttacking` 變 false 回 Idle）。
想把撲咬拆成「蓄力 / 撲 / 退」三段動畫，可以在 Attack_Melee 裡做 Sub-State Machine，用 `AttackPhase` 切換。

**目前沒有放動畫片段**（模型是 Quad）。之後有 2D 動畫時，把 Clip 拖到對應狀態的 Motion 即可。
腳本用 `GetComponentInChildren<Animator>()` 找 Animator，所以 Animator 放在 `Model` 或更下層都可以（只能有一個）。
程式也可以直接讀：`enemy.IsAttacking`、`enemy.CurrentAttackType`、`enemy.CurrentAttackPhase`、`enemy.IsJumping`、`enemy.IsGrounded`、`enemy.FacingRight`、`enemy.FacingDirection`、`enemy.HealthPercent`。
近戰想讓傷害時間點跟動畫同步：勾選 `useAnimationEvent`，在攻擊動畫加 Animation Event 呼叫 `AnimEvent_AttackHit`。

## Tag / Layer
- 敵人本體 Tag = `Enemies`，子彈 Tag = `Enemies_Attack`。
- **所有物件 Layer 都維持 Default，沒有動 Collision Layer 設定**，留給組長之後設定。
- 子彈用 Trigger Collider + Kinematic Rigidbody 判定命中，所以 Layer 碰撞矩陣設好後會直接生效。
