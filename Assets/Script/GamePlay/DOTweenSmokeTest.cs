using DG.Tweening;
using UnityEngine;
using UnityEngine.SceneManagement;

public class DOTweenSmokeTest : MonoBehaviour
{
    private Tween scaleTween;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CreateTestCube()
    {
        if (SceneManager.GetActiveScene().name != "SampleScene") return;

        Camera camera = Camera.main;
        if (camera == null) return;

        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = "DOTween Test Cube";
        cube.transform.position = camera.transform.position + camera.transform.forward * 4f;
        cube.transform.localScale = Vector3.one * 0.5f;
        cube.AddComponent<DOTweenSmokeTest>();
    }

    private void Start()
    {
        scaleTween = transform.DOScale(1f, 0.6f).SetLoops(-1, LoopType.Yoyo);
    }

    private void OnDestroy()
    {
        scaleTween?.Kill();
    }
}
