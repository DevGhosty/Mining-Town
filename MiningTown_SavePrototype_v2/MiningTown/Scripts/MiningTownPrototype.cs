using System;
using System.Collections.Generic;
using UnityEngine;

namespace MiningTown
{
    [DefaultExecutionOrder(-100)]
    [RequireComponent(typeof(SaveManager))]
    [DisallowMultipleComponent]
    public sealed partial class MiningTownPrototype : MonoBehaviour
    {
        private SaveManager saves;
        private static readonly Vector3 CameraOffset = new Vector3(0, 18f, -15f);
        private float gameplayCameraSize;

        private void Start()
        {
            saves = GetComponent<SaveManager>();
            if (useArtBibleScenery)
            {
                art = TownArtAtlas.Load();
            }
            if (!editable)
            {
                BuildWorld();
            }
            BuildValleyExpansion();
            BuildTownspeople();
            FindRoads();
            if (art == null)
            {
                ApplyCainosArt();
            }
            else
            {
                DressValley();
            }
            BuildMineLanding();
            BuildForestry();
            BuildElectionProps();
            saves.StateChanged += RefreshWorld;
            RefreshWorld();
            SnapCamera();
            ApplyExplorerArt();
            gameplayCameraSize = sceneCamera.orthographicSize;
            FrameTitle();
            ReadAudioSettings();
            StartSoundscape();
            gameplayEffects = gameObject.AddComponent<AudioSource>();
            gameplayEffects.playOnAwake = false;
            houseRepairCue = Resources.Load<AudioClip>("MiningTownAudio/HouseRepair");
            bridgeRepairCue = Resources.Load<AudioClip>("MiningTownAudio/BridgeRepair");
        }

        private void Update()
        {
            UpdateSoundtrack();
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            Vector2 screenPoint;
            pointerReleased = PrototypeInput.PointerReleased(out screenPoint);
            pointer = ScreenToUi(screenPoint);
#endif
            if (player == null)
            {
                return;
            }
            if (pendingAction != null)
            {
                UpdateConfirmationInput();
                return;
            }
            if (interfaceScreen == InterfaceScreen.Title)
            {
                UpdateTitleMenuInput();
                return;
            }
            if (interfaceScreen == InterfaceScreen.Paused)
            {
                if (PrototypeInput.MenuPressed() || PrototypeInput.SkipCutscenePressed())
                {
                    if (showSettings || showSaveTools)
                    {
                        showSettings = showSaveTools = false;
                    }
                    else
                    {
                        ResumeGame();
                    }
                }
                return;
            }
            if (openingActive)
            {
                if (PrototypeInput.SkipCutscenePressed())
                {
                    FinishOpening();
                }
                else if (PrototypeInput.InteractPressed() || Time.unscaledTime - openingStartedAt >= OpeningShotDuration)
                {
                    AdvanceOpening();
                }
                return;
            }
            if (UpdateChapterFinale())
            {
                return;
            }
            bool escapeToPause = !mapOpen && conversation.Mode == NpcMode.Exploring
                && PrototypeInput.SkipCutscenePressed();
            if (PrototypeInput.MenuPressed() || escapeToPause)
            {
                OpenPauseMenu();
                return;
            }

            UpdateActivePlayTime();
            RefreshWindfalls();
            if (ElectionPlaying)
            {
                if (PrototypeInput.SkipCutscenePressed())
                {
                    EndElection();
                }
                else if (PrototypeInput.InteractPressed() || Time.unscaledTime - voteShotAt >= 4.7f)
                {
                    AdvanceElection();
                }
                return;
            }
            if (HandleNpcInput())
            {
                return;
            }
            if (PrototypeInput.MapPressed())
            {
                mapOpen = !mapOpen;
                return;
            }
            if (mapOpen)
            {
                if (PrototypeInput.SkipCutscenePressed())
                {
                    mapOpen = false;
                }
                return;
            }
            if (fallingTree >= 0)
            {
                return;
            }
            Vector2 input = PrototypeInput.Movement();
            if (input.sqrMagnitude > 0f)
            {
                float multiplier = IsOnRoad(player.position) ? roadSpeedMultiplier : 1f;
                float distance = 5f * multiplier * Mathf.Min(Time.deltaTime, 0.05f);
                // Each move goes through the normal wall, river and bridge checks.
                int steps = Mathf.Max(1, Mathf.CeilToInt(distance / 0.3f));
                float step = distance / steps;
                for (int i = 0; i < steps; i++)
                    saves.MovePlayer(input.x * step, input.y * step);
            }
            player.position = StatePosition();
            if (PrototypeInput.InteractPressed())
            {
                Interact();
            }
        }

        private void LateUpdate()
        {
            if (sceneCamera == null || player == null || interfaceScreen != InterfaceScreen.Playing)
            {
                return;
            }
            UpdateExplorerArt();
            AnimateTownspeople();
            if (art != null)
            {
                FadeRoofOverPlayer();
            }
            if (ChapterFinalePlaying)
            {
                FrameChapterFinale();
                return;
            }
            if (ElectionPlaying) { FrameElection(); return; }
            if (conversation.Indoors)
            {
                return;
            }
            if (openingActive)
            {
                FrameOpening();
                return;
            }
            Vector3 target = new Vector3(player.position.x, 0, player.position.z) + OutdoorCameraOffset;
            sceneCamera.transform.position = Vector3.Lerp(sceneCamera.transform.position, target,
                1f - Mathf.Exp(-9f * Time.deltaTime));
        }

        private Vector3 StatePosition()
        { return new Vector3(saves.State.playerX, saves.State.playerY, saves.State.playerZ); }

        private Vector3 OutdoorCameraOffset { get { return art == null ? CameraOffset : CameraOffset + Vector3.forward*1.65f; } }

        private void SnapCamera()
        {
            if (sceneCamera != null)
            {
                sceneCamera.transform.position = new Vector3(player.position.x, 0, player.position.z) + OutdoorCameraOffset;
            }
        }

        private void OnDestroy()
        {
            if (saves != null) { saves.StateChanged -= RefreshWorld; WorldLayout.ResetLayout(); }
            if (!Application.isPlaying)
            {
                return;
            }
            DestroyExplorerFrames();
            if (wheelTexture != null)
            {
                Destroy(wheelTexture);
            }
            if (mapIconAtlas != null)
            {
                Destroy(mapIconAtlas);
            }
            if (art != null)
            {
                art.Dispose();
            }
            if (pathMask != null)
            {
                Destroy(pathMask);
            }
            foreach (Sprite sprite in residentFrames)
                if (sprite != null)
                {
                    Destroy(sprite);
                }
            foreach (Material material in materials)
                if (material != null)
                {
                    Destroy(material);
                }
        }
    }
}
