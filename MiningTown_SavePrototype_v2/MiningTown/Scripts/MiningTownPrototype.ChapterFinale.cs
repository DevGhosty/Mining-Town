using UnityEngine;

namespace MiningTown
{
    public sealed partial class MiningTownPrototype
    {
        private enum ChapterFinaleShot { Inactive, Bridge, MainStreet, Credits }

        private const float ChapterFinaleShotDuration = 4.5f;
        private ChapterFinaleShot chapterFinaleShot;
        private float chapterFinaleShotStartedAt;
        private GUIStyle chapterCreditsTitleStyle;
        private GUIStyle chapterCreditsBylineStyle;

        private bool ChapterFinalePlaying => chapterFinaleShot != ChapterFinaleShot.Inactive;

        private bool UpdateChapterFinale()
        {
            if (!ChapterFinalePlaying)
            {
                if (saves.State.chapterOneFinaleSeen || !ExpansionRules.Complete(saves.State) ||
                    ElectionPlaying || conversation.Indoors)
                {
                    return false;
                }

                ShowChapterFinaleShot(ChapterFinaleShot.Bridge);
                return true;
            }

            if (PrototypeInput.SkipCutscenePressed())
            {
                if (chapterFinaleShot == ChapterFinaleShot.Credits)
                {
                    FinishChapterFinale();
                }
                else
                {
                    ShowChapterFinaleShot(ChapterFinaleShot.Credits);
                }
            }
            else if (PrototypeInput.InteractPressed() || (chapterFinaleShot != ChapterFinaleShot.Credits &&
                Time.unscaledTime - chapterFinaleShotStartedAt >= ChapterFinaleShotDuration))
            {
                AdvanceChapterFinale();
            }

            return true;
        }

        private void AdvanceChapterFinale()
        {
            switch (chapterFinaleShot)
            {
                case ChapterFinaleShot.Bridge:
                    ShowChapterFinaleShot(ChapterFinaleShot.MainStreet);
                    break;
                case ChapterFinaleShot.MainStreet:
                    ShowChapterFinaleShot(ChapterFinaleShot.Credits);
                    break;
                case ChapterFinaleShot.Credits:
                    FinishChapterFinale();
                    break;
            }
        }

        private void ShowChapterFinaleShot(ChapterFinaleShot shot)
        {
            chapterFinaleShot = shot;
            chapterFinaleShotStartedAt = Time.unscaledTime;
            FrameChapterFinale();
        }

        private void FinishChapterFinale()
        {
            chapterFinaleShot = ChapterFinaleShot.Inactive;
            saves.MarkChapterOneFinaleSeen();
            sceneCamera.orthographicSize = gameplayCameraSize;
            SnapCamera();
        }

        private void FrameChapterFinale()
        {
            float elapsed = Time.unscaledTime - chapterFinaleShotStartedAt;
            float progress = Mathf.SmoothStep(0f, 1f, elapsed / ChapterFinaleShotDuration);
            Vector3 focus;
            if (chapterFinaleShot == ChapterFinaleShot.Bridge)
            {
                float riverMiddle = (WorldLayout.RiverSouth + WorldLayout.RiverNorth) / 2f;
                focus = new Vector3(WorldLayout.BridgeX + Mathf.Lerp(-2f, 1f, progress), 0f,
                    riverMiddle + Mathf.Lerp(-1.8f, 1.8f, progress));
                sceneCamera.orthographicSize = gameplayCameraSize * Mathf.Lerp(1f, 1.22f, progress);
            }
            else
            {
                // The credits hold on the last view of Main Street, including when the player skips ahead.
                if (chapterFinaleShot == ChapterFinaleShot.Credits)
                {
                    progress = 1f;
                }

                focus = new Vector3(Mathf.Lerp(-5f, .5f, progress), 0f, .5f);
                sceneCamera.orthographicSize = gameplayCameraSize * Mathf.Lerp(1.2f, 1.4f, progress);
            }

            sceneCamera.transform.position = focus + CameraOffset;
        }

        private void DrawChapterFinale()
        {
            if (chapterFinaleShot == ChapterFinaleShot.Credits)
            {
                DrawChapterCredits();
                return;
            }

            float elapsed = Time.unscaledTime - chapterFinaleShotStartedAt;
            ScreenShade(.75f * (1f - Mathf.Clamp01(elapsed / .45f)));
            FramedPanel(new Rect(24, 20, 285, 42), PanelInk);
            GUI.Label(new Rect(36, 26, 261, 30), "Chapter One Restored", headingStyle);

            string title = "The bridge is open";
            string caption = "The repaired span connects the town and the old mine again.";
            if (chapterFinaleShot == ChapterFinaleShot.MainStreet)
            {
                title = "The lights are back";
                caption = "The last building has been repaired, and light spills onto Main Street again.";
            }

            FramedPanel(new Rect(24, 539, 1232, 157), PanelInk);
            GUI.Label(new Rect(47, 554, 820, 43), title, titleStyle);
            GUI.Label(new Rect(47, 607, 780, 68), caption, openingCaptionStyle);
            if (Button(new Rect(850, 622, 154, 47), "Continue [E]", primaryButtonStyle))
            {
                AdvanceChapterFinale();
            }
            else if (Button(new Rect(1018, 622, 210, 47), "Skip to credits [Esc]"))
            {
                ShowChapterFinaleShot(ChapterFinaleShot.Credits);
            }
        }

        private void DrawChapterCredits()
        {
            if (chapterCreditsTitleStyle == null)
            {
                chapterCreditsTitleStyle = new GUIStyle(mastheadStyle) { alignment = TextAnchor.MiddleCenter };
                chapterCreditsBylineStyle = new GUIStyle(titleStyle) { alignment = TextAnchor.MiddleCenter };
            }

            ScreenShade(.72f);
            FramedPanel(new Rect(265, 145, 750, 430), PanelInk);
            GUI.Label(new Rect(305, 180, 670, 42), "MINING TOWN", tagStyle);
            GUI.Label(new Rect(305, 225, 670, 100), "Chapter One Restored", chapterCreditsTitleStyle);
            Panel(new Rect(465, 346, 350, 2), TimberBrown);
            GUI.Label(new Rect(305, 365, 670, 64), "Made by Steven & Henry", chapterCreditsBylineStyle);
            if (Button(new Rect(490, 480, 300, 55), "Return to town [E]", primaryButtonStyle))
            {
                FinishChapterFinale();
            }
        }
    }
}
