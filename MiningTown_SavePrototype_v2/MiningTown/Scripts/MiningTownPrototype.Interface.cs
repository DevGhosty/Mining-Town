using System;
using UnityEngine;

namespace MiningTown
{
    public sealed partial class MiningTownPrototype
    {
        private enum InterfaceScreen { Title, Playing, Paused }
        private enum TitleChoice { None, Resume, NewGame, Continue }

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

        private GUIStyle titleStyle, headingStyle, textStyle, smallStyle, buttonStyle, primaryButtonStyle, tagStyle;
        private GUIStyle openingCaptionStyle;
        private bool mapOpen;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        private Vector2 pointer;
        private bool pointerReleased;
#endif
        private Action pendingAction;
        private string pendingTitle;
        private bool confirmSelected;

        private InterfaceScreen interfaceScreen = InterfaceScreen.Title;
        private TitleChoice titleChoice;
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
            voteShotAt += pausedSeconds;
            recentActionAt += pausedSeconds;
            interfaceScreen = InterfaceScreen.Playing;
        }

        private void BeginNewGame()
        {
            mapOpen = false;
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
            mapOpen = false;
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
                mapOpen = false;
            }
        }

        private void UpdateTitleMenuInput()
        {
            TitleChoice first = TitleChoice.NewGame;
            if (hasSession)
            {
                first = TitleChoice.Resume;
            }
            TitleChoice last = TitleChoice.NewGame;
            if (saves.HasLocalSave)
            {
                last = TitleChoice.Continue;
            }

            int direction = PrototypeInput.MenuDirectionPressed();
            if (direction != 0)
            {
                TitleChoice next = titleChoice + direction;
                if (next < first)
                {
                    next = first;
                    if (direction < 0)
                    {
                        next = last;
                    }
                }
                else if (next > last)
                {
                    next = first;
                }
                titleChoice = next;
            }
            if (PrototypeInput.MenuAcceptPressed())
            {
                if (titleChoice == TitleChoice.None)
                {
                    titleChoice = first;
                }
                ChooseTitleOption(titleChoice);
            }
        }

        private void ChooseTitleOption(TitleChoice choice)
        {
            switch (choice)
            {
                case TitleChoice.Resume:
                    ResumeGame();
                    break;
                case TitleChoice.NewGame:
                    ConfirmIfDirty("Start a new game?", BeginNewGame);
                    break;
                case TitleChoice.Continue:
                    ConfirmIfDirty("Load saved progress?", TryLoadFromTitle);
                    break;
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
                if (Button(new Rect(116, y, 403, 48), "Resume game", primaryButtonStyle, titleChoice == TitleChoice.Resume))
                {
                    ChooseTitleOption(TitleChoice.Resume);
                }
                y += 58;
            }
            GUIStyle newGameStyle = primaryButtonStyle;
            if (hasSession)
            {
                newGameStyle = buttonStyle;
            }
            if (Button(new Rect(116, y, 403, 48), "New game", newGameStyle, titleChoice == TitleChoice.NewGame))
            {
                ChooseTitleOption(TitleChoice.NewGame);
            }
            if (saves.HasLocalSave && Button(new Rect(116, y + 58, 403, 48), "Continue from save",
                focused: titleChoice == TitleChoice.Continue))
            {
                ChooseTitleOption(TitleChoice.Continue);
            }

            string help = "Tab / arrows to choose   ·   Enter to select\nWASD / arrows to move   ·   E to interact";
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
                titleChoice = TitleChoice.None;
                interfaceScreen = InterfaceScreen.Title;
                StopGameplayEffects();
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
                StopGameplayEffects();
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

        private void Styles()
        {
            if (titleStyle != null)
            {
                return;
            }
            interfaceFont = Resources.Load<Font>("MiningTownUI/PixelifySans");
            mastheadStyle = DisplayStyle(56);
            titleStyle = DisplayStyle(32);
            headingStyle = LabelStyle(20, true);
            textStyle = LabelStyle(18, false);
            counterStyle = LabelStyle(18, true);
            counterStyle.alignment = TextAnchor.MiddleLeft;
            rightCounterStyle = LabelStyle(20, true);
            rightCounterStyle.alignment = TextAnchor.MiddleRight;
            smallStyle = LabelStyle(16, false);
            smallStyle.normal.textColor = Ash;
            dimStyle = LabelStyle(16, false);
            dimStyle.normal.textColor = Ash;
            restoredStyle = LabelStyle(16, true);
            restoredStyle.normal.textColor = RestoredGreen;
            openingCaptionStyle = LabelStyle(20, false);
            tagStyle = LabelStyle(16, true);
            tagStyle.alignment = TextAnchor.MiddleCenter;
            buttonStyle = new GUIStyle
            {
                font = interfaceFont, fontSize = 18, wordWrap = true, alignment = TextAnchor.MiddleCenter,
                padding = new RectOffset(8, 8, 2, 2)
            };
            primaryButtonStyle = new GUIStyle(buttonStyle) { fontStyle = FontStyle.Bold };
        }

        private GUIStyle LabelStyle(int size, bool bold)
        {
            var style = new GUIStyle(GUI.skin.label)
            {
                font = interfaceFont, fontSize = size, wordWrap = true
            };
            if (bold)
            {
                style.fontStyle = FontStyle.Bold;
            }
            style.normal.textColor = Parchment;
            return style;
        }

        private static void Panel(Rect rect, Color color)
        {
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = old;
        }

        private Vector2 GuiPointer()
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            return pointer;
#else
            return Event.current.mousePosition;
#endif
        }

        private bool Button(Rect rect, string caption, GUIStyle style = null, bool focused = false)
        {
            if (style == null)
            {
                style = buttonStyle;
            }
            bool hovered = GUI.enabled && rect.Contains(GuiPointer());
            Color face = Charcoal;
            Color border = TimberBrown;
            Color ink = Parchment;
            if (style == primaryButtonStyle)
            {
                face = Amber;
                border = DustTan;
                ink = PanelInk;
            }
            if (hovered)
            {
                face = DustTan;
                border = Amber;
                ink = PanelInk;
            }
            if (!GUI.enabled)
            {
                face = PanelInk;
                border = Charcoal;
                ink = Ash;
            }
            Panel(rect, border);
            Panel(new Rect(rect.x + 2, rect.y + 2, rect.width - 4, rect.height - 4), face);
            if (focused && GUI.enabled)
            {
                Panel(new Rect(rect.x + 5, rect.y + 5, 4, rect.height - 10), ink);
            }
            style.normal.textColor = ink;
            style.hover.textColor = ink;
            style.active.textColor = ink;
            style.focused.textColor = ink;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            GUI.Box(rect, caption, style);
            if (hovered && pointerReleased && Event.current.type == EventType.Repaint)
            {
                pointerReleased = false;
                return true;
            }
            return false;
#else
            return GUI.Button(rect, caption, style);
#endif
        }

        private void OnGUI()
        {
            if (saves == null || player == null)
            {
                return;
            }
            Matrix4x4 oldMatrix = GUI.matrix;
            Vector2 offset = UiOffset;
            float scale = UiScale;
            GUI.matrix = Matrix4x4.TRS(new Vector3(offset.x, offset.y, 0), Quaternion.identity,
                new Vector3(scale, scale, 1));
            Styles();
            GUI.enabled = pendingAction == null;
            if (interfaceScreen == InterfaceScreen.Title)
            {
                DrawTitleMenu();
            }
            else if (interfaceScreen == InterfaceScreen.Paused)
            {
                DrawPauseMenu();
            }
            else if (openingActive)
            {
                DrawOpening();
            }
            else if (ChapterFinalePlaying)
            {
                DrawChapterFinale();
            }
            else
            {
                DrawGameplayInterface();
            }
            GUI.enabled = true;
            if (pendingAction != null)
            {
                DrawConfirmation();
            }
            GUI.matrix = oldMatrix;
        }

        private void DrawConfirmation()
        {
            ScreenShade(0.61f);
            FramedPanel(new Rect(330, 245, 620, 230), PanelInk);
            GUI.Label(new Rect(356, 270, 568, 42), pendingTitle, titleStyle);
            GUI.Label(new Rect(356, 320, 568, 65), "Unsaved progress in the current session will be lost.", textStyle);
            if (Button(new Rect(356, 397, 274, 49), "Continue", primaryButtonStyle, confirmSelected))
            {
                AcceptConfirmation();
            }
            if (Button(new Rect(647, 397, 274, 49), "Cancel", focused: !confirmSelected))
            {
                pendingAction = null;
            }
        }

        private void UpdateConfirmationInput()
        {
            if (PrototypeInput.SkipCutscenePressed() ||
                (interfaceScreen == InterfaceScreen.Paused && PrototypeInput.MenuPressed()))
            {
                pendingAction = null;
                return;
            }
            if (PrototypeInput.MenuDirectionPressed() != 0)
            {
                confirmSelected = !confirmSelected;
            }
            if (PrototypeInput.MenuAcceptPressed())
            {
                if (confirmSelected)
                {
                    AcceptConfirmation();
                }
                else
                {
                    pendingAction = null;
                }
            }
        }

        private void AcceptConfirmation()
        {
            Action action = pendingAction;
            pendingAction = null;
            action();
        }

        private void ConfirmIfDirty(string title, Action action)
        {
            if (!saves.HasUnsavedChanges)
            {
                action();
                return;
            }
            pendingTitle = title;
            pendingAction = action;
            confirmSelected = false;
        }

        private void DrawGameplayInterface()
        {
            if (ElectionPlaying)
            {
                DrawElection();
            }
            else if (minecartOpen)
            {
                DrawMinecart();
            }
            else if (conversation.Mode == NpcMode.ShopStock)
            {
                DrawStock();
            }
            else if (conversation.Talking)
            {
                DrawNpcDialogue();
            }
            else if (conversation.InStore)
            {
                DrawStore();
            }
            else if (conversation.InMine)
            {
                DrawMineLanding();
            }
            else if (mapOpen)
            {
                DrawExpandedMap();
            }
            else
            {
                DrawWorldLabels();
                DrawHud();
                return;
            }

            if (Button(new Rect(1080, 8, 176, 35), "Pause [M]"))
            {
                OpenPauseMenu();
            }
        }
    }
}
