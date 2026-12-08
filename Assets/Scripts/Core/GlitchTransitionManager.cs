using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AjnaMed.Core
{
    /// <summary>
    /// Performs a radial digital glitch transition starting from a world-space UI button
    /// across the XR camera view and loads the target scene cleanly.
    /// </summary>
    public class GlitchTransitionManager : MonoBehaviour
    {
        private static GlitchTransitionManager _instance;

        [SerializeField] private float expandDuration = 0.45f;
        [SerializeField] private float holdDuration = 0.08f;
        [SerializeField] private float resolveDuration = 0.40f;

        private Material _glitchMaterial;
        private GameObject _overlayQuad;
        private bool _isTransitioning;

        private static readonly int ProgressProp = Shader.PropertyToID("_Progress");
        private static readonly int OriginUVProp = Shader.PropertyToID("_OriginUV");

        public static GlitchTransitionManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    var go = new GameObject("GlitchTransitionManager");
                    _instance = go.AddComponent<GlitchTransitionManager>();
                    DontDestroyOnLoad(go);
                }
                return _instance;
            }
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);
        }

        public void TransitionToScene(string sceneName, Vector3 worldOrigin)
        {
            if (_isTransitioning) return;
            StartCoroutine(TransitionRoutine(sceneName, worldOrigin));
        }

        private IEnumerator TransitionRoutine(string sceneName, Vector3 worldOrigin)
        {
            _isTransitioning = true;
            EnsureOverlayAttached();

            Vector2 originUV = new Vector2(0.5f, 0.5f);
            Camera cam = Camera.main;
            if (cam != null)
            {
                Vector3 vp = cam.WorldToViewportPoint(worldOrigin);
                if (vp.z > 0f)
                    originUV = new Vector2(Mathf.Clamp01(vp.x), Mathf.Clamp01(vp.y));
            }

            if (_glitchMaterial != null)
            {
                _glitchMaterial.SetVector(OriginUVProp, new Vector4(originUV.x, originUV.y, 0f, 0f));
                _glitchMaterial.SetFloat(ProgressProp, 0f);
            }

            if (_overlayQuad != null)
                _overlayQuad.SetActive(true);

            // 1. Expand glitch radially from SELECT button
            float t = 0f;
            while (t < expandDuration)
            {
                t += Time.unscaledDeltaTime;
                float p = Mathf.Lerp(0f, 0.54f, Mathf.Clamp01(t / expandDuration));
                if (_glitchMaterial != null) _glitchMaterial.SetFloat(ProgressProp, p);
                yield return null;
            }

            if (_glitchMaterial != null) _glitchMaterial.SetFloat(ProgressProp, 0.55f);

            // 2. Load target scene while covered
            AsyncOperation loadOp = SceneManager.LoadSceneAsync(sceneName);
            while (loadOp != null && !loadOp.isDone)
                yield return null;

            yield return new WaitForSecondsRealtime(holdDuration);

            // Re-attach overlay to the new scene's Main Camera
            EnsureOverlayAttached();
            if (_overlayQuad != null) _overlayQuad.SetActive(true);

            // 3. Dissolve glitch into new scene
            t = 0f;
            while (t < resolveDuration)
            {
                t += Time.unscaledDeltaTime;
                float p = Mathf.Lerp(0.55f, 1.0f, Mathf.Clamp01(t / resolveDuration));
                if (_glitchMaterial != null) _glitchMaterial.SetFloat(ProgressProp, p);
                yield return null;
            }

            if (_glitchMaterial != null) _glitchMaterial.SetFloat(ProgressProp, 0f);
            if (_overlayQuad != null) _overlayQuad.SetActive(false);

            _isTransitioning = false;
        }

        private void EnsureOverlayAttached()
        {
            if (_glitchMaterial == null)
            {
                Shader sh = Shader.Find("AjnaMed/XRGlitchTransition");
                if (sh != null)
                    _glitchMaterial = new Material(sh);
            }

            Camera cam = Camera.main;
            if (cam == null) return;

            if (_overlayQuad == null)
            {
                _overlayQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                _overlayQuad.name = "XR_GlitchOverlay";
                var col = _overlayQuad.GetComponent<Collider>();
                if (col != null) Destroy(col);
                var mr = _overlayQuad.GetComponent<MeshRenderer>();
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                if (_glitchMaterial != null) mr.sharedMaterial = _glitchMaterial;
                DontDestroyOnLoad(_overlayQuad);
            }

            _overlayQuad.transform.SetParent(cam.transform, false);
            _overlayQuad.transform.localPosition = new Vector3(0f, 0f, 0.35f);
            _overlayQuad.transform.localRotation = Quaternion.identity;
            _overlayQuad.transform.localScale = new Vector3(1.2f, 1.2f, 1f);
        }
    }
}
