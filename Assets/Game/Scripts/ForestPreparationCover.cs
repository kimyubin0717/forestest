using UnityEngine;

public sealed class ForestPreparationCover : MonoBehaviour
{
    [Header("드래그 연결 — 준비 작업과 흙 덮개")]
    [Tooltip("광산 입구나 집터의 준비 전용 ForestWorkTree를 넣으세요.")]
    public ForestWorkTree preparation;
    [Tooltip("준비가 완료되면 숨길 흙 덮개 오브젝트를 넣으세요.")]
    public GameObject cover;
    void LateUpdate()
    {
        if(preparation != null && cover != null) cover.SetActive(!preparation.Prepared);
    }
}
