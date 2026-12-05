using UnityEngine;

public class BillboardScript : MonoBehaviour
{
    private Transform mainCameraTransform;

    void Start()
    {
        // 自動抓取場景中的主相機
        if (Camera.main != null)
        {
            mainCameraTransform = Camera.main.transform;
        }
    }

    void LateUpdate()
    {
        mainCameraTransform = Camera.main.transform;
        if (mainCameraTransform != null)
        {
            // 讓 Quad 的前方（Z軸）指向相機
            transform.LookAt(mainCameraTransform.position);

            // 因為 Quad 的正面預設是朝向 Z 軸的反方向 (Back)
            // 如果你的 Quad 轉過去後發現反過來了，請把下面這行的註解拿掉：
            transform.Rotate(0, 180, 0);
        }
    }
}