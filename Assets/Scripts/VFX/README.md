# VFX 粒子特效

像素方塊風格的粒子特效，包含敵人受擊、敵人死亡、火焰與煙霧。

## 檔案

| 檔案                                                               | 用途                                        |
| ------------------------------------------------------------------ | ------------------------------------------- |
| [EnemyHitVFX.cs](EnemyHitVFX.cs)                                   | 掛在敵人身上，受擊與死亡時自動播放特效      |
| [Editor/ParticleEffectBuilder.cs](Editor/ParticleEffectBuilder.cs) | Editor 選單，一鍵生成所有粒子 Prefab 與材質 |

## 特效 Prefab

位置在 `Assets/Prefabs/VFX`，材質在 `Assets/Materials/VFX`。

| Prefab           | 內容                                   | 播放方式           |
| ---------------- | -------------------------------------- | ------------------ |
| `VFX_EnemyHit`   | 紅白方塊噴濺與白色閃光                 | 播一次後自動刪除   |
| `VFX_EnemyDeath` | 暗紅方塊噴發並在地面彈跳，附閃光與煙   | 播一次後自動刪除   |
| `VFX_Fire`       | 分段變色火焰，附火星、黑煙與橘色點光源 | 持續循環           |
| `VFX_Smoke`      | 煙霧彈，先爆開一團再持續冒煙約 6 秒    | 結束後自動刪除     |

## 使用方式

### 敵人受擊與死亡

敵人 Prefab 已掛好 `EnemyHitVFX`，不需要額外設定。新增敵人時有兩種做法

- 在敵人 Prefab 上加 `EnemyHitVFX`，把 `Hit Effect Prefab` 與 `Death Effect Prefab` 拉進去
- 執行 `Tools > VFX > Attach Hit VFX To Enemy Prefabs`，會自動處理 `Assets/Prefabs/Enemies` 底下所有敵人

特效預設在敵人 Collider 的中心生成。若位置不對，取消 `Use Collider Center` 並調整 `Spawn Offset`。

### 火焰與煙霧道具

在道具的程式裡直接生成對應的 Prefab

```csharp
[SerializeField] private ParticleSystem fireEffect;

private void Ignite(Vector3 position)
{
    Instantiate(fireEffect, position, Quaternion.identity);
}
```

- `VFX_Fire` 會持續燃燒，不用時要自己 `Destroy`
- `VFX_Smoke` 播完會自動刪除。要讓煙一直存在，在 Inspector 勾選 `Looping`，並把 `Stop Action` 改成 `None`

## 注意事項

- Prefab 已經生成並 commit，一般情況不需要再執行生成選單
- `Tools > VFX > Build Particle Prefabs` 會覆蓋這 4 個 Prefab，在 Inspector 調過的參數會被蓋掉
- 想調整特效請直接在 Inspector 修改 Prefab，或改 `ParticleEffectBuilder.cs` 裡的數值後重新生成
