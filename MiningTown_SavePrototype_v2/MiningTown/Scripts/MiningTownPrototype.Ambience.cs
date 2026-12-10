using UnityEngine;

namespace MiningTown
{
    public sealed partial class MiningTownPrototype
    {
        private AudioSource valleyAir, riverCurrent, mineDrips, storeRoom;

        private AudioSource CreateSoundtrackSource(string clipName, bool loop)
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
            source.volume = 0f;
            return source;
        }

        private AudioSource introMusic;
        private AudioSource gameplayEffects;
        private AudioClip houseRepairCue, bridgeRepairCue;

        private void StartSoundscape()
        {
            valleyAir = CreateSoundtrackSource("ValleyAir", true);
            riverCurrent = CreateSoundtrackSource("RiverCurrent", true);
            mineDrips = CreateSoundtrackSource("MineDrips", true);
            storeRoom = CreateSoundtrackSource("StoreRoom", true);
            introMusic = CreateSoundtrackSource("Windswept", false);
        }

        private void PlayOpeningMusic()
        {
            if (musicEnabled && openingActive && introMusic != null)
            {
                introMusic.volume = .38f;
                introMusic.Play();
            }
        }

        private void PlayGameplayEffect(AudioClip clip)
        {
            if (clip != null && effectsEnabled)
            {
                gameplayEffects.PlayOneShot(clip, .65f);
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
            if (introMusic != null && introMusic.isPlaying && (!openingActive || !musicEnabled))
            {
                introMusic.volume = Mathf.MoveTowards(introMusic.volume, 0, Time.unscaledDeltaTime * .48f);
                if (introMusic.volume == 0)
                {
                    introMusic.Stop();
                }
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
            SetAmbienceLevel(valleyAir, openingActive ? air * .55f : air);
            SetAmbienceLevel(riverCurrent, outside ? .78f * riverLevel : 0);
            SetAmbienceLevel(mineDrips, conversation.InMine ? .88f : outside ? .38f * portalLevel : 0);
            SetAmbienceLevel(storeRoom, conversation.InStore ? .76f : 0);
        }

        private static void SetAmbienceLevel(AudioSource source, float level)
        {
            if (source == null)
            {
                return;
            }
            if (!source.isPlaying && source.clip.loadState == AudioDataLoadState.Loaded)
            {
                source.Play();
            }
            source.volume = Mathf.Lerp(source.volume, level, 1f - Mathf.Exp(-2f * Time.unscaledDeltaTime));
        }
    }
}
