using AjnaMed.Core;
using AjnaMed.Medical;
using UnityEngine;
using UnityEngine.UI;

namespace AjnaMed.UI
{
    /// <summary>
    /// Controls the Level 01 room side console (Anatomy X-Ray toggle + Return to Entrance).
    /// </summary>
    public class RoomReturnConsoleUI : MonoBehaviour
    {
        [SerializeField] private PatientAnatomyController anatomyController;
        [SerializeField] private Button xrayToggleButton;
        [SerializeField] private Button returnEntranceButton;
        [SerializeField] private string entranceSceneName = "HospitalEntrance";

        private void Awake()
        {
            if (xrayToggleButton != null && anatomyController != null)
                xrayToggleButton.onClick.AddListener(anatomyController.ToggleXRay);

            if (returnEntranceButton != null)
            {
                returnEntranceButton.onClick.AddListener(() =>
                {
                    GlitchTransitionManager.Instance.TransitionToScene(
                        entranceSceneName,
                        returnEntranceButton.transform.position);
                });
            }
        }
    }
}
