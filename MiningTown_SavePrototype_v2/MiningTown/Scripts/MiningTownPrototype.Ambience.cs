using System.Collections.Generic;
using UnityEngine;

namespace MiningTown
{
    public sealed partial class MiningTownPrototype
    {
        private AudioSource valleyAir, riverCurrent, mineDrips, storeRoom;

        private AudioSource introMusic, townMusic, arcadeMusic;
        private AudioSource houseRepairSound, bridgeRepairSound, axeSound;
        private AudioSource cartRevealSound, wheelTickSound, prizeWinSound, prizeEmptySound;
        private readonly List<AudioSource> gameplayEffects = new List<AudioSource>();

        private AudioSource CreateSoundSource(string clipName, bool loop, float volume)
        {
            var clip = Resources.Load<AudioClip>("MiningTownAudio/" + clipName);
            if (clip == null)
            {
                return null;
            }
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.clip = clip;
            source.loop = loop;
            source.volume = volume;
            return source;
        }

        private void StartSoundscape()
        {
            valleyAir = CreateSoundSource("ValleyAir", true, 0f);
            riverCurrent = CreateSoundSource("RiverCurrent", true, 0f);
            mineDrips = CreateSoundSource("MineDrips", true, 0f);
            storeRoom = CreateSoundSource("StoreRoom", true, 0f);
            introMusic = CreateSoundSource("Windswept", false, 0f);
            townMusic = CreateSoundSource("ASmallFireWillDo", true, 0f);
            arcadeMusic = CreateSoundSource("DeepHumidity", true, 0f);

            // Load short effects at startup so the first repair or cart reveal can play immediately.
            houseRepairSound = CreateEffectSource("HouseRepair");
            bridgeRepairSound = CreateEffectSource("BridgeRepair");
            axeSound = CreateEffectSource("AxeStrike");
            cartRevealSound = CreateEffectSource("CartReveal");
            wheelTickSound = CreateEffectSource("WheelTick");
            prizeWinSound = CreateEffectSource("PrizeWin");
            prizeEmptySound = CreateEffectSource("PrizeEmpty");
        }

        private AudioSource CreateEffectSource(string clipName)
        {
            AudioSource source = CreateSoundSource(clipName, false, 1f);
            if (source != null)
            {
                gameplayEffects.Add(source);
            }
            return source;
        }

        private void PlayOpeningMusic()
        {
            if (musicEnabled && openingActive && introMusic != null)
            {
                introMusic.volume = .38f;
                introMusic.Play();
            }
        }

        private void PlayGameplayEffect(AudioSource source)
        {
            if (source != null && effectsEnabled)
            {
                source.Play();
            }
        }

        private void StopGameplayEffects()
        {
            foreach (AudioSource source in gameplayEffects)
            {
                source.Stop();
            }
        }

        private void UpdateSoundtrack()
        {
            if (saves == null || player == null)
            {
                return;
            }
            if (interfaceScreen == InterfaceScreen.Title || !effectsEnabled)
            {
                MuteSoundscape();
            }
            else
            {
                UpdateAmbience();
            }
            UpdateMusic();
        }

        private void UpdateMusic()
        {
            bool inGame = interfaceScreen != InterfaceScreen.Title;
            if (!inGame || !openingActive || !musicEnabled)
            {
                FadeMusic(introMusic, 0f);
            }

            float townVolume = 0f;
            float arcadeVolume = 0f;
            if (inGame && musicEnabled && !openingActive)
            {
                if (minecartOpen)
                {
                    arcadeVolume = .18f;
                }
                else
                {
                    townVolume = .30f;
                }
            }

            FadeMusic(townMusic, townVolume);
            FadeMusic(arcadeMusic, arcadeVolume);
        }

        private static void FadeMusic(AudioSource source, float targetVolume)
        {
            if (source == null)
            {
                return;
            }
            if (targetVolume > 0f && !source.isPlaying)
            {
                source.volume = 0f;
                source.Play();
            }

            source.volume = Mathf.MoveTowards(source.volume, targetVolume, Time.unscaledDeltaTime * .55f);
            if (source.volume == 0f && targetVolume == 0f && source.isPlaying)
            {
                source.Stop();
            }
        }

        private void MuteSoundscape()
        {
            FadeAmbienceToSilence(valleyAir);
            FadeAmbienceToSilence(riverCurrent);
            FadeAmbienceToSilence(mineDrips);
            FadeAmbienceToSilence(storeRoom);
        }

        private static void FadeAmbienceToSilence(AudioSource source)
        {
            if (source != null && source.isPlaying)
            {
                source.volume = Mathf.MoveTowards(source.volume, 0, Time.unscaledDeltaTime * 2f);
                if (source.volume == 0)
                {
                    source.Stop();
                }
            }
        }

        private void UpdateAmbience()
        {
            Vector3 position = player.position;
            if (openingActive)
            {
                position = sceneCamera.transform.position - CameraOffset;
            }
            float bankDistance = Mathf.Max(0, Mathf.Max(WorldLayout.RiverSouth - position.z, position.z - WorldLayout.RiverNorth));
            float riverLevel = Mathf.SmoothStep(1, 0, Mathf.InverseLerp(.7f, 9f, bankDistance));
            float portalDistance = Vector2.Distance(new Vector2(position.x,position.z), new Vector2(WorldLayout.MineX,WorldLayout.MineDoorZ));
            float portalLevel = Mathf.SmoothStep(1, 0, Mathf.InverseLerp(1f, 5.5f, portalDistance));
            bool outside = !conversation.Indoors;
            float forestLevel = position.x < -22f || position.z > 40f ? .86f : .66f;
            float air = outside ? forestLevel * (1 - .50f * riverLevel) * (1 - .52f * portalLevel) : 0;
            float airVolume = air * .5f;
            if (openingActive)
            {
                airVolume *= .55f;
            }
            float riverVolume = 0f;
            float mineLevel = 0f;
            float storeVolume = 0f;
            if (outside)
            {
                riverVolume = .42f * riverLevel;
                mineLevel = .20f * portalLevel;
            }
            else if (conversation.InMine)
            {
                mineLevel = .45f;
            }
            else if (conversation.InStore)
            {
                storeVolume = .40f;
            }
            if (minecartOpen)
            {
                mineLevel *= .35f;
            }
            SetAmbienceLevel(valleyAir, airVolume);
            SetAmbienceLevel(riverCurrent, riverVolume);
            SetAmbienceLevel(mineDrips, mineLevel);
            SetAmbienceLevel(storeRoom, storeVolume);
        }

        private static void SetAmbienceLevel(AudioSource source, float level)
        {
            if (source == null)
            {
                return;
            }
            if (level <= .001f)
            {
                FadeAmbienceToSilence(source);
                return;
            }
            if (!source.isPlaying && source.clip.loadState == AudioDataLoadState.Loaded)
            {
                source.volume = 0f;
                source.Play();
            }
            source.volume = Mathf.Lerp(source.volume, level, 1f - Mathf.Exp(-2f * Time.unscaledDeltaTime));
        }
    }
}
