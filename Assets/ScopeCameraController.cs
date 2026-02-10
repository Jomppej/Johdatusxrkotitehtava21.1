using UnityEngine;

public class ScopeCameraController : MonoBehaviour
{
    [SerializeField] private Transform vrCamera;
    [SerializeField] private Renderer backLensRenderer;
    [SerializeField] private float zoomMultiplier = 3f;
    [SerializeField] private float maxViewAngle = 30f;

    private Camera scopeCamera;

    void Start()
    {
        scopeCamera = GetComponent<Camera>();

        // Zoom: pääkameran FOV jaettuna zoomilla
        Camera mainCam = vrCamera.GetComponent<Camera>();
        scopeCamera.fieldOfView = mainCam.fieldOfView / zoomMultiplier;
    }

    void LateUpdate()
    {
        // Kameran rotaatio seuraa pelaajan katsetta
        transform.rotation = vrCamera.rotation;

        // Laske kulma: katsotaanko scopea tarpeeksi suoraan
        Vector3 toScope = (backLensRenderer.transform.position - vrCamera.position).normalized;
        float angle = Vector3.Angle(vrCamera.forward, toScope);

        // Jos katsoo liian vinosta, piilota linssi ja sammuta kamera
        bool visible = angle < maxViewAngle;
        backLensRenderer.enabled = visible;
        scopeCamera.enabled = visible;
    }
}