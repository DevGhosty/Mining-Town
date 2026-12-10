using UnityEngine;

namespace MiningTown
{
    public sealed partial class MiningTownPrototype
    {
        private const float OpeningShotDuration = 8f;
        private float openingStartedAt;
        private int openingShot;
        private bool openingActive;

        private static readonly string[] OpeningTitles =
        {
            "The mountain trail", "A town in the valley", "The first crossing"
        };

        private static readonly string[] OpeningCaptions =
        {
            "You set out through the mountains. By dusk, the trail is gone and you can no longer find your way back.",
            "Below the trees, you find an old mining town. The mine has closed, but a few families still call this valley home.",
            "Cal waits by the broken bridge. Back on Main Street, a woman with a garden fork waves to you from the old miner's house."
        };

        private void FrameTitle()
        {
            // Leave the right side open to show the main street behind the title menu.
            Vector3 focus = new Vector3(WorldLayout.SpawnX - 7f, 0, WorldLayout.SpawnZ + 4f);
            sceneCamera.transform.position = focus + CameraOffset;
            sceneCamera.orthographicSize = gameplayCameraSize * 1.25f;
        }

        private void AdvanceOpening()
        {
            if (openingShot == OpeningCaptions.Length - 1)
            {
                FinishOpening();
                return;
            }

            openingShot++;
            openingStartedAt = Time.unscaledTime;
        }

        private void FinishOpening()
        {
            openingActive = false;
            sceneCamera.orthographicSize = gameplayCameraSize;
            SnapCamera();
        }

        private void FrameOpening()
        {
            float progress = Mathf.SmoothStep(0f, 1f, (Time.unscaledTime - openingStartedAt) / OpeningShotDuration);
            Vector3 focus;
            switch (openingShot)
            {
                case 0:
                    focus = new Vector3(Mathf.Lerp(-14f, -11f, progress), 0, Mathf.Lerp(-11f, -8f, progress));
                    sceneCamera.orthographicSize = gameplayCameraSize * 0.8f;
                    break;
                case 1:
                    focus = new Vector3(Mathf.Lerp(-6f, 3f, progress), 0, 0);
                    sceneCamera.orthographicSize = gameplayCameraSize * 1.35f;
                    break;
                default:
                    focus = new Vector3(WorldLayout.BridgeX - 2f, 0,
                        Mathf.Lerp(WorldLayout.BridgeApproachZ, WorldLayout.RiverNorth, progress));
                    sceneCamera.orthographicSize = gameplayCameraSize;
                    break;
            }
            sceneCamera.transform.position = focus + CameraOffset;
        }

        private void DrawOpening()
        {
            FramedPanel(new Rect(24, 20, 245, 50), PanelInk);
            GUI.Label(new Rect(40, 25, 211, 40), "Mining Town", titleStyle);
            FramedPanel(new Rect(24, 539, 1232, 157), PanelInk);
            GUI.Label(new Rect(47, 554, 820, 43), OpeningTitles[openingShot], titleStyle);
            GUI.Label(new Rect(47, 607, 852, 70), OpeningCaptions[openingShot], openingCaptionStyle);
            string next = "Continue [E]";
            if (openingShot == OpeningCaptions.Length - 1)
            {
                next = "Enter town [E]";
            }
            bool advance = Button(new Rect(912, 622, 150, 47), next, primaryButtonStyle);
            bool skip = Button(new Rect(1074, 622, 150, 47), "Skip intro [Esc]");
            if (skip)
            {
                FinishOpening();
            }
            else if (advance)
            {
                AdvanceOpening();
            }
        }
    }
}
