using UnityEngine;

namespace MiningTown
{
    public sealed partial class MiningTownPrototype
    {
        private enum InterfaceScreen { Title, Playing, Paused }

        private static readonly Color Charcoal = new Color32(45, 49, 57, 255);
        private static readonly Color PanelInk = new Color32(33, 35, 38, 251);
        private static readonly Color TimberBrown = new Color32(115, 83, 62, 255);
        private static readonly Color DustTan = new Color32(182, 154, 117, 255);
        private static readonly Color FadedGreen = new Color32(99, 119, 84, 255);
        private static readonly Color MutedTeal = new Color32(62, 120, 122, 255);
        private static readonly Color Amber = new Color32(228, 173, 86, 255);
        private static readonly Color Parchment = new Color32(247, 233, 205, 255);
        private static readonly Color Ash = new Color32(196, 184, 164, 255);
        private static readonly Color RestoredGreen = new Color32(176, 208, 142, 255);

        private InterfaceScreen interfaceScreen = InterfaceScreen.Title;
        private bool hasSession;
        private bool showSettings;
        private bool showSaveTools;
        private string titleStatus;
        private float pausedAt;
        private bool musicEnabled;
        private bool effectsEnabled;
        private static readonly string MusicPreference = "MiningTown.Music";
        private static readonly string EffectsPreference = "MiningTown.Effects";
        private Font interfaceFont;
        private GUIStyle mastheadStyle, counterStyle, rightCounterStyle, dimStyle, restoredStyle;
        private SaveData hudState;
        private int displayedWood, displayedHonor;
        private float woodChangedAt, honorChangedAt;

        private static float UiScale => Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
        private static Vector2 UiOffset => new Vector2((Screen.width - 1280 * UiScale) / 2f,
            (Screen.height - 720 * UiScale) / 2f);

        private static Vector2 ScreenToUi(Vector2 point)
        {
            return (new Vector2(point.x, Screen.height - point.y) - UiOffset) / UiScale;
        }

        private void ScreenShade(float opacity)
        {
            Vector2 margin = UiOffset / UiScale;
            Panel(new Rect(-margin.x, -margin.y, 1280 + 2 * margin.x, 720 + 2 * margin.y),
                new Color(0.07f, 0.07f, 0.09f, opacity));
        }

        private void FramedPanel(Rect rect, Color face)
        {
            Panel(new Rect(rect.x + 5, rect.y + 5, rect.width, rect.height), new Color(0.08f, 0.07f, 0.07f, 0.68f));
            Panel(rect, TimberBrown);
            Panel(new Rect(rect.x + 2, rect.y + 2, rect.width - 4, rect.height - 4), face);
            Panel(new Rect(rect.x + 5, rect.y + 4, rect.width - 10, 1), DustTan);
            Panel(new Rect(rect.x + 3, rect.y + 3, 3, 3), Amber);
            Panel(new Rect(rect.xMax - 6, rect.y + 3, 3, 3), Amber);
        }

        private GUIStyle DisplayStyle(int size)
        {
            GUIStyle style = LabelStyle(size, false);
            style.normal.textColor = Amber;
            return style;
        }

        private void ReadAudioSettings()
        {
            musicEnabled = PlayerPrefs.GetInt(MusicPreference, 1) == 1;
            effectsEnabled = PlayerPrefs.GetInt(EffectsPreference, 1) == 1;
        }

        private void OpenPauseMenu()
        {
            if (interfaceScreen != InterfaceScreen.Playing)
            {
                return;
            }
            interfaceScreen = InterfaceScreen.Paused;
            showSettings = false;
            showSaveTools = false;
            pausedAt = Time.unscaledTime;
        }

        private void ResumeGame()
        {
            // The spinner uses unscaled time for its animation. Exclude time spent in menus.
            float pausedSeconds = Time.unscaledTime - pausedAt;
            spinStartedAt += pausedSeconds;
            revealedAt += pausedSeconds;
            interfaceScreen = InterfaceScreen.Playing;
        }

        private void ResetInteraction()
        {
            if (IsInMaraShop)
            {
                LeaveMaraShop();
            }
            npcInteractionState = NpcInteractionState.Idle;
            mapOpen = false;
        }

        private void BeginNewGame()
        {
            ResetInteraction();
            saves.NewSession();
            hasSession = true;
            interfaceScreen = InterfaceScreen.Playing;
            openingActive = true;
            openingStartedAt = Time.unscaledTime;
            openingShot = 0;
            FrameOpening();
            PlayOpeningMusic();
        }

        private void LoadGame()
        {
            SaveData previous = saves.State;
            saves.LoadLocal();
            if (previous == saves.State)
            {
                return;
            }
            ResetInteraction();
            hasSession = true;
            interfaceScreen = InterfaceScreen.Playing;
            FinishOpening();
        }

        private void ImportGame()
        {
            SaveData previous = saves.State;
            saves.ImportJson();
            if (previous != saves.State)
            {
                ResetInteraction();
            }
        }

        private void DrawTitleMenu()
        {
            ScreenShade(0.39f);
            FramedPanel(new Rect(85, 112, 465, 495), PanelInk);
            Panel(new Rect(116, 149, 78, 4), Amber);
            GUI.Label(new Rect(110, 171, 417, 82), "Mining Town", mastheadStyle);
            GUI.Label(new Rect(117, 260, 380, 53), "Explore the valley and help its residents rebuild.", textStyle);

            float y = 330;
            if (hasSession)
            {
                if (Button(new Rect(116, y, 403, 48), "Resume game", primaryButtonStyle))
                {
                    ResumeGame();
                }
                y += 58;
            }
            GUIStyle newGameStyle = primaryButtonStyle;
            if (hasSession)
            {
                newGameStyle = buttonStyle;
            }
            if (Button(new Rect(116, y, 403, 48), "New game", newGameStyle))
            {
                ConfirmIfDirty("Start a new game?", BeginNewGame);
            }
            if (saves.HasLocalSave && Button(new Rect(116, y + 58, 403, 48), "Continue from save"))
            {
                ConfirmIfDirty("Load saved progress?", TryLoadFromTitle);
            }

            string help = "WASD / arrows to move   ·   E to interact";
            if (titleStatus != null)
            {
                help = titleStatus;
            }
            GUI.Label(new Rect(117, 536, 400, 53), help, smallStyle);
        }

        private void TryLoadFromTitle()
        {
            LoadGame();
            if (interfaceScreen == InterfaceScreen.Title)
            {
                titleStatus = saves.Status;
            }
        }

        private void DrawPauseMenu()
        {
            ScreenShade(0.68f);
            FramedPanel(new Rect(365, 82, 550, 556), PanelInk);
            GUI.Label(new Rect(399, 105, 478, 56), "Paused", mastheadStyle);
            Panel(new Rect(402, 173, 476, 2), TimberBrown);

            if (showSettings)
            {
                DrawAudioSettings();
                return;
            }
            if (showSaveTools)
            {
                DrawSaveTools();
                return;
            }

            if (Button(new Rect(402, 200, 476, 55), "Resume game [M]", primaryButtonStyle))
            {
                ResumeGame();
            }
            if (Button(new Rect(402, 267, 231, 49), "Save game"))
            {
                saves.SaveLocal();
            }
            GUI.enabled = saves.HasLocalSave && pendingAction == null;
            if (Button(new Rect(647, 267, 231, 49), "Load game"))
            {
                ConfirmIfDirty("Load saved progress?", LoadGame);
            }
            GUI.enabled = pendingAction == null;
            if (Button(new Rect(402, 328, 476, 49), "Audio settings"))
            {
                showSettings = true;
            }
#if !UNITY_WEBGL || UNITY_EDITOR
            if (Button(new Rect(402, 389, 476, 49), "Save tools"))
            {
                showSaveTools = true;
            }
#endif
            if (Button(new Rect(402, 450, 476, 49), "Main menu"))
            {
                titleStatus = null;
                interfaceScreen = InterfaceScreen.Title;
            }

            string status = saves.Status;
            if (saves.HasUnsavedChanges)
            {
                status = "Unsaved progress\n" + status;
            }
            GUI.Label(new Rect(402, 526, 478, 81), status, smallStyle);
        }

        private void DrawAudioSettings()
        {
            GUI.Label(new Rect(402, 200, 460, 33), "Audio settings", headingStyle);
            DrawAudioRow(251, "Music", ref musicEnabled, MusicPreference);
            DrawAudioRow(317, "Sound effects", ref effectsEnabled, EffectsPreference);
            if (Button(new Rect(402, 480, 476, 49), "Back"))
            {
                showSettings = false;
            }
        }

        private void DrawAudioRow(float y, string caption, ref bool enabled, string preference)
        {
            GUI.Label(new Rect(402, y + 10, 240, 36), caption, textStyle);
            string value = "Off";
            GUIStyle style = buttonStyle;
            if (enabled)
            {
                value = "On";
                style = primaryButtonStyle;
            }
            if (!Button(new Rect(672, y, 206, 51), value, style))
            {
                return;
            }
            enabled = !enabled;
            int stored = 0;
            if (enabled)
            {
                stored = 1;
            }
            PlayerPrefs.SetInt(preference, stored);
            PlayerPrefs.Save();
            if (!effectsEnabled)
            {
                gameplayEffects.Stop();
            }
        }

        private void DrawSaveTools()
        {
            GUI.Label(new Rect(402, 200, 460, 33), "Save tools", headingStyle);
            if (Button(new Rect(402, 248, 476, 49), "Export saved game"))
            {
                saves.ExportJson();
            }
            if (Button(new Rect(402, 309, 476, 49), "Import saved game"))
            {
                ConfirmIfDirty("Import saved progress?", ImportGame);
            }
            if (Button(new Rect(402, 370, 476, 49), "Open save folder"))
            {
                saves.OpenSaveFolder();
            }
            if (Button(new Rect(402, 431, 476, 49), "Back"))
            {
                showSaveTools = false;
            }
            GUI.Label(new Rect(402, 520, 478, 90), saves.Status, smallStyle);
        }

        private void UpdateHudValues()
        {
            SaveData state = saves.State;
            if (hudState != state)
            {
                hudState = state;
                woodChangedAt = honorChangedAt = float.NegativeInfinity;
            }
            else
            {
                if (displayedWood != state.wood)
                {
                    woodChangedAt = Time.unscaledTime;
                }
                if (displayedHonor != state.honor)
                {
                    honorChangedAt = Time.unscaledTime;
                }
            }
            displayedWood = state.wood;
            displayedHonor = state.honor;
        }

        private void DrawHudCounter(float y, string caption, int value, float changedAt, bool wood)
        {
            Rect row = new Rect(24, y, 260, 42);
            Color fill = PanelInk;
            if (Time.unscaledTime - changedAt < 1.05f)
            {
                fill = TimberBrown;
            }
            FramedPanel(row, fill);
            if (wood)
            {
                Panel(new Rect(38, y + 15, 18, 12), TimberBrown);
                Panel(new Rect(52, y + 15, 8, 12), DustTan);
                Panel(new Rect(38, y + 14, 16, 3), DustTan);
                Panel(new Rect(54, y + 19, 3, 4), TimberBrown);
            }
            else
            {
                Panel(new Rect(45, y + 11, 7, 20), Amber);
                Panel(new Rect(39, y + 17, 19, 8), Amber);
            }
            GUI.Label(new Rect(70, y + 7, 100, 28), caption, counterStyle);
            GUI.Label(new Rect(170, y + 6, 97, 29), value.ToString(), rightCounterStyle);
        }
    }
}
