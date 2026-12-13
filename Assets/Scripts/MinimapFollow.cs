using UnityEngine;
using UnityEngine.InputSystem;

public class MinimapFollow : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public Transform player;
    public GameObject minimap;

    public GameObject largeMap;
    public Transform playerMarker;
    public Vector3 miniMapScale = new Vector3(1f, 1f, 1f);
    public Vector3 largeMapScale = new Vector3(3f, 3f, 3f);

    public float smallHeight = 30f;
    public float smallOrthoSize = 20f;

    public Vector3 islandCenter = new Vector3(0f, 150f, 0f);
    public float largeOrthoSize = 150f;
    

    private Camera mapCam;
    private bool isLargeMapOpen = false;
    public float height;

    private InputAction openMapAction;
    void Start()
    {
        mapCam = GetComponent<Camera>();

        if (minimap != null) minimap.SetActive(true);
        if (largeMap != null) largeMap.SetActive(false);
        if(playerMarker != null) playerMarker.localScale = miniMapScale;
    }

    // Update is called once per frame

    void OnEnable()
    {
        openMapAction = InputSystem.actions.FindAction("OpenMap");
        openMapAction.performed += openMap;
        openMapAction.Enable();
    }
    private void OnDisable()
    {
        openMapAction.performed -= openMap;
        openMapAction.Disable();
    }

    void openMap(InputAction.CallbackContext context)
    {
        if (InputSystem.actions.FindAction("OpenMap").IsPressed()) 
        {
            isLargeMapOpen = !isLargeMapOpen;

            if (minimap != null)
            {
                minimap.SetActive(!isLargeMapOpen);
            }
            if (largeMap != null)
            {
                largeMap.SetActive(isLargeMapOpen);
            }
            if ( playerMarker != null)
            {
                playerMarker.localScale = isLargeMapOpen ? largeMapScale : miniMapScale;
            }

        }
    }

    void Update()
    {
        
    }

    void LateUpdate()
    {
        if(player == null ) return;

        if (isLargeMapOpen)
        {
            // Center over the whole island and zoom out
            transform.position = islandCenter;
            if (mapCam != null && mapCam.orthographic)
                mapCam.orthographicSize = largeOrthoSize;
        }
        else
        {
            // Follow player closely in the corner minimap
            transform.position = new Vector3(player.position.x, player.position.y + smallHeight, player.position.z);
            if (mapCam != null && mapCam.orthographic)
                mapCam.orthographicSize = smallOrthoSize;
        }
    }
}
