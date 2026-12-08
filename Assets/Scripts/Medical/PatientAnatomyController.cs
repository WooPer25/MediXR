using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AjnaMed.Medical
{
    /// <summary>
    /// Controls the NIH Human Reference Atlas patient outer skin and nested internal organs
    /// so trainees can toggle between realistic outer body and X-Ray anatomy inspection.
    /// </summary>
    public class PatientAnatomyController : MonoBehaviour
    {
        [SerializeField] private Renderer[] skinRenderers;
        [SerializeField] private GameObject internalOrgansRoot;
        [SerializeField] private Material opaqueSkinMaterial;
        [SerializeField] private Material xraySkinMaterial;
        [SerializeField] private TextMeshProUGUI xrayButtonLabel;

        private bool _xrayEnabled;

        private void Awake()
        {
            ApplyMode();
        }

        public void ToggleXRay()
        {
            _xrayEnabled = !_xrayEnabled;
            ApplyMode();
        }

        private void ApplyMode()
        {
            if (internalOrgansRoot != null)
                internalOrgansRoot.SetActive(_xrayEnabled);

            Material targetMat = _xrayEnabled ? xraySkinMaterial : opaqueSkinMaterial;
            if (skinRenderers != null && targetMat != null)
            {
                foreach (var r in skinRenderers)
                {
                    if (r != null) r.sharedMaterial = targetMat;
                }
            }

            if (xrayButtonLabel != null)
                xrayButtonLabel.text = _xrayEnabled ? "ANATOMY X-RAY: ON" : "ANATOMY X-RAY: OFF";
        }
    }
}
