using UnityEngine;
using BigInteger = System.Numerics.BigInteger;

namespace MiningTown
{
    public sealed partial class MiningTownPrototype
    {
        private enum MinecartPhase { PickCart, TakeOrDouble, Spinning, Result }

        private static readonly string[] CartNames = { "Left cart", "Middle cart", "Right cart" };
        private static readonly string[] MinecartCues = { "CartReveal", "WheelTick", "PrizeWin", "PrizeEmpty" };
        private static readonly Color MineGold = Amber;
        private static readonly Color MineTeal = new Color32(130, 197, 188, 255);
        private readonly int[] cartPrizes = new int[3];
        private readonly AudioClip[] minecartClips = new AudioClip[MinecartCues.Length];

        private const float WheelSpinSeconds = 1.6f;
        private const float WheelHoldSeconds = 0.4f;
        private const int WheelSize = 96;

        private AudioSource mineMusic;
        private Texture2D wheelTexture;
        private int wheelChance;
        private int spinRoll, lastWheelNotch;
        private float spinStartedAt, wheelAngle, wheelLandingAngle;
        private bool minecartClipsLoaded;
        private GUIStyle mineScoreStyle, mineChoiceStyle;
        private SaveData minecartSession;
        private MinecartPhase minecartPhase;
        private BigInteger revealedPrize, roundScore, bestScore;
        private int doubleStreak, bestStreak;
        private bool MinecartSpinning => minecartPhase == MinecartPhase.Spinning;
        private int MinecartWinChance => 80 - 10 * Mathf.Min(doubleStreak, 7);
        private string roundResult;
        private float revealedAt;

        private void OpenMinecart()
        {
            if (minecartSession != saves.State)
            {
                minecartSession = saves.State;
                bestStreak = minecartSession.minecartBestDoubleStreak;
                GameRules.TryReadBankedScore(minecartSession, out bestScore);
                StartMinecartRound();
            }
            else if (minecartPhase == MinecartPhase.Result)
            {
                StartMinecartRound();
            }

            if (!minecartClipsLoaded)
            {
                for (int i = 0; i < minecartClips.Length; i++)
                    minecartClips[i] = Resources.Load<AudioClip>("MiningTownAudio/" + MinecartCues[i]);
                minecartClipsLoaded = true;
            }
        }

        private void StartMinecartRound()
        {
            for (int i = 0; i < cartPrizes.Length; i++)
                cartPrizes[i] = i + 1;
            for (int i = cartPrizes.Length - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (cartPrizes[i], cartPrizes[j]) = (cartPrizes[j], cartPrizes[i]);
            }
            doubleStreak = 0;
            minecartPhase = MinecartPhase.PickCart;
        }

        private void RevealCart(int index)
        {
            revealedPrize = cartPrizes[index];
            revealedAt = Time.unscaledTime;
            minecartPhase = MinecartPhase.TakeOrDouble;
            PlayMinecartCue(0);
        }

        private void FinishMinecartRound(BigInteger score)
        {
            roundScore = score;
            saves.RecordMinecartRound(score, bestStreak);
            bestScore = BigInteger.Max(bestScore, score);
            revealedAt = Time.unscaledTime;
            minecartPhase = MinecartPhase.Result;
            if (score.IsZero)
            {
                roundResult = "The wheel landed on BUST";
                PlayMinecartCue(3);
            }
            else
            {
                roundResult = "Prize banked";
                PlayMinecartCue(2);
            }
        }

        private void StartWheelSpin()
        {
            spinRoll = Random.Range(0, 10000);
            // A roll sets both the outcome and the pointer position on the matching wedge.
            wheelLandingAngle = 3f * 360f + (spinRoll + 0.5f) * 0.036f;
            wheelAngle = 18f;
            lastWheelNotch = -1;
            spinStartedAt = Time.unscaledTime;
            minecartPhase = MinecartPhase.Spinning;
        }

        private void UpdateWheelSpin()
        {
            float elapsed = Time.unscaledTime - spinStartedAt;
            float remaining = 1f - Mathf.Clamp01(elapsed / WheelSpinSeconds);
            wheelAngle = Mathf.Lerp(wheelLandingAngle, 18f, remaining * remaining * remaining);
            int notch = Mathf.FloorToInt(wheelAngle / 36f);
            if (notch != lastWheelNotch)
            {
                lastWheelNotch = notch;
                PlayMinecartCue(1);
            }

            if (elapsed < WheelSpinSeconds + WheelHoldSeconds)
            {
                return;
            }

            if (spinRoll >= MinecartWinChance * 100)
            {
                FinishMinecartRound(BigInteger.Zero);
                return;
            }

            revealedPrize *= 2;
            doubleStreak++;
            bestStreak = Mathf.Max(bestStreak, doubleStreak);
            revealedAt = Time.unscaledTime;
            minecartPhase = MinecartPhase.TakeOrDouble;
            PlayMinecartCue(2);
        }

        private static string MinecartPoints(BigInteger points)
        {
            string digits = points.ToString();
            if (digits.Length <= 10)
            {
                return digits;
            }
            return digits.Substring(0, 1) + "." + digits.Substring(1, 2) + "e" + (digits.Length - 1);
        }

        private void PlayMinecartCue(int index)
        {
            PlayGameplayEffect(minecartClips[index]);
        }

        private void DrawMinecart()
        {
            if (mineScoreStyle == null)
            {
                mineScoreStyle = LabelStyle(58, true);
                mineScoreStyle.alignment = TextAnchor.MiddleCenter;
                mineScoreStyle.normal.textColor = MineGold;
                mineChoiceStyle = new GUIStyle(buttonStyle) { fontSize = 18 };
            }

            ScreenShade(0.88f);
            FramedPanel(new Rect(132, 48, 1016, 624), PanelInk);
            GUI.Label(new Rect(168, 72, 780, 28), "OLD MINE  /  RETIRED MINER", smallStyle);
            GUI.Label(new Rect(168, 106, 600, 42), "LUCKY MINECART", titleStyle);
            GUI.Label(new Rect(168, 150, 940, 30),
                $"Rounds {saves.State.minecartRounds}     Best banked {MinecartPoints(bestScore)}     Double streak {doubleStreak}     Best streak {bestStreak}", textStyle);

            switch (minecartPhase)
            {
                case MinecartPhase.PickCart: DrawCartChoices(); break;
                case MinecartPhase.TakeOrDouble:
                case MinecartPhase.Spinning: DrawWheelChoice(); break;
                case MinecartPhase.Result: DrawMinecartResult(); break;
            }

            GUI.enabled = !MinecartSpinning;
            bool back = Button(new Rect(934, 69, 178, 36), "Back to miner [Esc]");
            GUI.enabled = true;
            if (back)
            {
                ReturnToArcadeMiner();
            }
        }

        private void DrawCartChoices()
        {
            GUI.Label(new Rect(168, 201, 940, 58),
                "“Pick a cart,” says the miner. “Each hides a different prize.”", headingStyle);
            for (int i = 0; i < CartNames.Length; i++)
            {
                float x = 168 + i * 319;
                FramedPanel(new Rect(x, 280, 306, 292), Charcoal);
                DrawCoveredCart(x + 153, 385);
                if (Button(new Rect(x + 24, 490, 258, 55), CartNames[i], mineChoiceStyle))
                {
                    RevealCart(i);
                }
            }
            GUI.Label(new Rect(168, 611, 940, 32), "Minecart points are for this minigame.", smallStyle);
        }

        private void DrawCoveredCart(float x, float y)
        {
            Panel(new Rect(x - 107, y + 58, 214, 5), new Color(0.37f, 0.36f, 0.32f));
            Panel(new Rect(x - 107, y + 68, 214, 5), new Color(0.21f, 0.22f, 0.22f));
            Panel(new Rect(x - 75, y + 7, 150, 40), new Color(0.28f, 0.34f, 0.35f));
            Panel(new Rect(x - 63, y - 32, 126, 38), new Color(0.43f, 0.29f, 0.19f));
            Panel(new Rect(x - 75, y - 12, 150, 18), new Color(0.58f, 0.41f, 0.26f));
            Panel(new Rect(x - 52, y + 37, 23, 22), new Color(0.03f, 0.05f, 0.05f));
            Panel(new Rect(x + 29, y + 37, 23, 22), new Color(0.03f, 0.05f, 0.05f));
            Panel(new Rect(x - 18, y - 18, 36, 48), MineGold);
            GUI.Label(new Rect(x - 6, y - 4, 18, 24), "?", headingStyle);
        }

        private void DrawWheelChoice()
        {
            bool spinning = MinecartSpinning;
            string status = "Your cart held a prize";
            float pointerAngle = 18f;
            if (spinning)
            {
                status = "The wheel is spinning…";
                pointerAngle = wheelAngle;
            }
            else if (doubleStreak > 0)
            {
                status = "Double! Bank it or spin again.";
            }

            GUI.Label(new Rect(168, 201, 940, 40), status, headingStyle);
            DrawMinecartWheel(new Rect(193, 252, 336, 336), pointerAngle);

            FramedPanel(new Rect(565, 260, 545, 177), Charcoal);
            GUI.Label(new Rect(587, 277, 501, 27), "CURRENT PRIZE", smallStyle);
            GUI.Label(new Rect(580, 301, 515, 83), MinecartPoints(revealedPrize), mineScoreStyle);
            GUI.Label(new Rect(587, 396, 505, 30),
                $"{MinecartWinChance}% double  ·  {100 - MinecartWinChance}% bust", headingStyle);

            if (!spinning)
            {
                if (Button(new Rect(565, 452, 262, 54), "Bank points", mineChoiceStyle))
                {
                    FinishMinecartRound(revealedPrize);
                }
                else if (Button(new Rect(839, 452, 271, 54), $"Spin for {MinecartPoints(revealedPrize * 2)}", primaryButtonStyle))
                {
                    StartWheelSpin();
                }
            }
            GUI.Label(new Rect(565, 529, 545, 55), "A bust loses this round’s prize. Bank it to lock in your score.", textStyle);
            Panel(new Rect(184, 610, 13, 13), MineTeal);
            GUI.Label(new Rect(205, 605, 170, 25), "Double the prize", smallStyle);
            Panel(new Rect(374, 610, 13, 13), new Color32(163, 78, 63, 255));
            GUI.Label(new Rect(395, 605, 180, 25), "Lose the prize", smallStyle);
        }

        private void DrawMinecartWheel(Rect rect, float angle)
        {
            if (wheelTexture == null || wheelChance != MinecartWinChance)
            {
                BuildWheelTexture();
            }
            GUI.DrawTexture(rect, wheelTexture);

            float radians = angle * Mathf.Deg2Rad;
            Vector2 direction = new Vector2(Mathf.Sin(radians), -Mathf.Cos(radians));
            // Snap the moving pointer to the same pixel grid as the wheel.
            float pixel = rect.width / WheelSize;
            for (int point = 0; point < 5; point++)
            {
                Vector2 location = rect.center + direction * (rect.width * (0.43f - point * 0.034f));
                float size = 4f * pixel;
                if (point == 4)
                {
                    size = 3f * pixel;
                }
                Panel(new Rect(Mathf.Round(location.x / pixel) * pixel - size / 2f,
                    Mathf.Round(location.y / pixel) * pixel - size / 2f, size, size), MineGold);
            }
        }

        private void BuildWheelTexture()
        {
            if (wheelTexture == null)
            {
                wheelTexture = new Texture2D(WheelSize, WheelSize, TextureFormat.RGBA32, false);
                wheelTexture.filterMode = FilterMode.Point;
                wheelTexture.wrapMode = TextureWrapMode.Clamp;
            }
            wheelChance = MinecartWinChance;
            var pixels = new Color32[WheelSize * WheelSize];
            for (int y = 0; y < WheelSize; y++)
            for (int x = 0; x < WheelSize; x++)
            {
                float dx = x + 0.5f - WheelSize / 2f;
                float dy = y + 0.5f - WheelSize / 2f;
                float radius = Mathf.Sqrt(dx * dx + dy * dy);
                if (radius >= 46f)
                {
                    continue;
                }

                float angle = Mathf.Repeat(Mathf.Atan2(dx, dy) * Mathf.Rad2Deg, 360f);
                bool doubleWedge = angle < wheelChance * 3.6f;
                Color32 color = new Color32(163, 78, 63, 255);
                Color32 highlight = new Color32(179, 92, 72, 255);
                if (doubleWedge)
                {
                    color = new Color32(64, 150, 129, 255);
                    highlight = new Color32(77, 170, 142, 255);
                }
                if (((x + y) & 3) == 0)
                {
                    color = highlight;
                }
                if (Mathf.Repeat(angle + 1f, 36f) < 2f)
                {
                    color = new Color32(42, 57, 52, 255);
                }
                if (radius >= 39f)
                {
                    color = new Color32(107, 67, 37, 255);
                }
                if (radius >= 42f || radius < 11f)
                {
                    color = new Color32(191, 129, 63, 255);
                }
                if (radius >= 44.5f || radius < 6f)
                {
                    color = new Color32(51, 34, 30, 255);
                }
                if (radius >= 40f && radius < 44f && Mathf.Repeat(angle + 2.5f, 36f) < 5f)
                {
                    color = new Color32(247, 198, 108, 255);
                }
                pixels[y * WheelSize + x] = color;
            }
            wheelTexture.SetPixels32(pixels);
            wheelTexture.Apply();
        }

        private void DrawMinecartResult()
        {
            GUI.Label(new Rect(168, 201, 940, 40), roundResult, headingStyle);
            DrawMinecartScore(roundScore);
            string minerLine = "The miner grins and covers the carts again.";
            if (roundScore.IsZero)
            {
                minerLine = "The miner sets out three fresh carts for the next round.";
            }
            GUI.Label(new Rect(168, 434, 940, 40), minerLine, textStyle);
            if (Button(new Rect(168, 506, 488, 55), "Play again", mineChoiceStyle))
            {
                StartMinecartRound();
            }
            if (Button(new Rect(680, 506, 432, 55), "Return to miner", mineChoiceStyle))
            {
                ReturnToArcadeMiner();
            }
            if (saves.State.minecartRounds > 0)
            {
                GUI.Label(new Rect(168, 610, 940, 32), "Eli’s supply map is unlocked. Keep playing or look for the marked crates.", smallStyle);
            }
        }

        private void DrawMinecartScore(BigInteger score)
        {
            float reveal = Mathf.SmoothStep(0f, 1f, (Time.unscaledTime - revealedAt) / 0.28f);
            FramedPanel(new Rect(168, 265, 944, 132), Charcoal);
            Color barColor = new Color(0.55f, 0.46f, 0.38f);
            if (score > 0)
            {
                barColor = MineTeal;
            }
            Panel(new Rect(168, 393, 944 * reveal, 4), barColor);
            string pointLabel = "points";
            if (score.IsOne)
            {
                pointLabel = "point";
            }
            GUI.Label(new Rect(168, 269 + 17 * (1f - reveal), 944, 117),
                $"+{MinecartPoints(score)} {pointLabel}", mineScoreStyle);
        }
    }
}
