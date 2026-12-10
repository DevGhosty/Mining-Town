using UnityEngine;

namespace MiningTown
{
    public sealed partial class MiningTownPrototype
    {
        private enum MinecartPhase { PickCart, TakeOrDouble, Spinning, Result }
        private static readonly string[] CartNames = { "Left cart", "Middle cart", "Right cart" };
        private static readonly string[] MinecartCues = { "CartReveal", "WheelTick", "PrizeWin", "PrizeEmpty" };
        private static readonly Color MineGold = new Color32(244, 192, 105, 255);
        private static readonly Color MineTeal = new Color32(130, 197, 188, 255);
        private readonly int[] cartPrizes = new int[3];
        private readonly AudioClip[] minecartClips = new AudioClip[MinecartCues.Length];
        private const float WheelSpinSeconds = 1.6f;
        private const float WheelHoldSeconds = .4f;
        private const int WheelSize = 96;
        private Texture2D wheelTexture;
        private int wheelChance, spinRoll, lastWheelNotch;
        private float spinStartedAt, wheelAngle, wheelLandingAngle, revealedAt;
        private bool minecartClipsLoaded;
        private GUIStyle mineScoreStyle, mineChoiceStyle;
        private MinecartPhase minecartPhase;
        private string bankedThisRound;
        private bool minecartOpen => conversation.Mode == NpcMode.PlayingMinecart;
        private bool MinecartSpinning => minecartOpen && minecartPhase == MinecartPhase.Spinning;
        private int MinecartWinChance => TownEconomy.DoubleChance(saves.State.cartDoubles);
        private bool CanStartMinecartRound => saves.State.wood >= TownEconomy.EntryWood;

        private void OpenMinecart()
        {
            if (!minecartClipsLoaded)
            {
                for (int i = 0; i < minecartClips.Length; i++)
                    minecartClips[i] = Resources.Load<AudioClip>("MiningTownAudio/" + MinecartCues[i]);
                minecartClipsLoaded = true;
            }
            if (saves.State.minecartHeld == "0")
            {
                DealCarts();
            }
            else
            {
                minecartPhase = MinecartPhase.TakeOrDouble;
            }
        }

        private void DealCarts()
        {
            for (int i = 0; i < cartPrizes.Length; i++) cartPrizes[i] = i + 1;
            for (int i = cartPrizes.Length - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                int swap = cartPrizes[j];
                cartPrizes[j] = cartPrizes[i];
                cartPrizes[i] = swap;
            }
            minecartPhase = MinecartPhase.PickCart;
        }

        private void RevealCart(int index)
        {
            if (minecartPhase != MinecartPhase.PickCart || !saves.PickCart(cartPrizes[index]))
            {
                return;
            }
            recentActionAt = revealedAt = Time.unscaledTime;
            minecartPhase = MinecartPhase.TakeOrDouble;
            PlayMinecartCue(0);
        }

        private void BankCart()
        {
            if (minecartPhase != MinecartPhase.TakeOrDouble)
            {
                return;
            }
            string prize = saves.State.minecartHeld;
            if (saves.BankCart())
            {
                ShowCartResult(prize);
            }
        }

        private void ShowCartResult(string coins)
        {
            bankedThisRound = coins;
            recentActionAt = revealedAt = Time.unscaledTime;
            minecartPhase = MinecartPhase.Result;
            PlayMinecartCue(coins == "0" ? 3 : 2);
        }

        private void PlayMinecartCue(int index) { PlayGameplayEffect(minecartClips[index]); }

        private void UseWheelKeys(int choice)
        {
            if (choice < 0)
            {
                return;
            }
            if (minecartPhase == MinecartPhase.PickCart && choice < 3)
            {
                RevealCart(choice);
            }
            else if (minecartPhase == MinecartPhase.TakeOrDouble)
            {
                if (choice == 0)
                {
                    BankCart();
                }

                if (choice == 1)
                {
                    StartWheelSpin();
                }
            }
            else if (minecartPhase == MinecartPhase.Result)
            {
                if (choice == 0 && CanStartMinecartRound)
                {
                    DealCarts();
                }

                if (choice == 1)
                {
                    BackFromNpc();
                }
            }
        }

        private void StartWheelSpin()
        {
            if (minecartPhase != MinecartPhase.TakeOrDouble)
            {
                return;
            }
            recentActionAt = Time.unscaledTime;
            spinRoll = Random.Range(0, 10000);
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

            if (!saves.ResolveSpin(spinRoll)) { OpenMinecart(); return; }
            if (saves.State.minecartHeld == "0")
            {
                ShowCartResult("0");
            }
            else
            {
                PlayMinecartCue(2);
                recentActionAt = revealedAt = Time.unscaledTime;
                minecartPhase = MinecartPhase.TakeOrDouble;
            }
        }

        private void DrawMinecart()
        {
            if (mineScoreStyle == null)
            {
                mineScoreStyle = LabelStyle(52, true);
                mineScoreStyle.alignment = TextAnchor.MiddleCenter;
                mineScoreStyle.normal.textColor = MineGold;
                mineChoiceStyle = new GUIStyle(buttonStyle) { fontSize = 18 };
            }
            ScreenShade(.88f);
            FramedPanel(new Rect(132, 48, 1016, 624), PanelInk);
            GUI.Label(new Rect(168, 72, 710, 28), "OLD MINE   /   ELI'S LANDING", smallStyle);
            GUI.Label(new Rect(168, 106, 660, 40), "Lucky Minecart", titleStyle);
            SaveData s = saves.State;
            GUI.Label(new Rect(168, 155, 940, 30), $"Wallet  {TownEconomy.Display(s.coins)} coins     Wood  {s.wood}     Rounds  {s.minecartRounds}     Best banked  {TownEconomy.Display(s.minecartBestBanked)}     Best streak  {s.minecartBestDoubleStreak}", textStyle);
            switch (minecartPhase)
            {
                case MinecartPhase.PickCart: DrawCartChoices(); break;
                case MinecartPhase.Result: DrawMinecartResult(); break;
                default: DrawWheelChoice(); break;
            }
            GUI.enabled = !MinecartSpinning;
            bool back = Button(new Rect(932, 68, 182, 38), "Back to Eli [Esc]");
            GUI.enabled = true;
            if (back)
            {
                BackFromNpc();
            }
        }

        private void DrawCartChoices()
        {
            bool enough = CanStartMinecartRound;
            GUI.Label(new Rect(168, 205, 936, 50), "Pick a cart for " + TownEconomy.EntryWood + " wood. Each hides 1, 2 or 3 coins.", headingStyle);
            for (int i = 0; i < CartNames.Length; i++)
            {
                float x = 168 + i * 319;
                FramedPanel(new Rect(x, 280, 306, 292), Charcoal);
                DrawCoveredCart(x + 153, 385);
                GUI.enabled = enough;
                bool picked = Button(new Rect(x + 24, 490, 258, 55), "[" + (i + 1) + "]  " + CartNames[i], mineChoiceStyle);
                GUI.enabled = true;
                if (picked) { RevealCart(i); return; }
            }
            GUI.Label(new Rect(168, 606, 940, 44), enough ? "Pay once when you pick. Finish any round to earn Eli's supply map." :
                "You need two wood. Fallen branches grow back near the mine path.", textStyle);
        }

        private void DrawCoveredCart(float x, float y)
        {
            if (art != null)
            {
                Sprite cart = art["OreCart"];
                Rect uv = cart.rect;
                uv.x /= cart.texture.width; uv.width /= cart.texture.width;
                uv.y /= cart.texture.height; uv.height /= cart.texture.height;
                GUI.DrawTextureWithTexCoords(new Rect(x-60,y-69,120,124),cart.texture,uv);
                return;
            }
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
            SaveData state = saves.State;
            GUI.Label(new Rect(168, 201, 940, 40), spinning ? "The wheel is spinning..." :
                state.cartDoubles > 0 ? "Double! Bank it or spin again." : "Your cart held a prize.", headingStyle);
            DrawMinecartWheel(new Rect(193, 252, 336, 336), spinning ? wheelAngle : 18f);
            Panel(new Rect(565, 260, 545, 177), new Color(.07f,.11f,.12f));
            GUI.Label(new Rect(587, 277, 501, 27), "COINS IN THE CART", smallStyle);
            GUI.Label(new Rect(580, 301, 515, 80), TownEconomy.Display(state.minecartHeld), mineScoreStyle);
            GUI.Label(new Rect(587, 396, 505, 30), $"{MinecartWinChance}% double  /  {100 - MinecartWinChance}% bust", headingStyle);
            if (!spinning)
            {
                if (Button(new Rect(565, 452, 262, 54), "[1] Bank coins", mineChoiceStyle))
                {
                    BankCart();
                }
                else if (Button(new Rect(839, 452, 271, 54), "[2] Spin to double", mineChoiceStyle))
                {
                    StartWheelSpin();
                }
            }
            GUI.Label(new Rect(565, 535, 545, 66), "A bust empties this cart. Coins already in your wallet are safe. Eli can hold your cart while you are away.", textStyle);
            Panel(new Rect(184, 612, 13, 13), MineTeal);
            GUI.Label(new Rect(205, 605, 170, 30), "Double the prize", smallStyle);
            Panel(new Rect(374, 612, 13, 13), new Color32(163, 78, 63, 255));
            GUI.Label(new Rect(395, 605, 170, 30), "Bust", smallStyle);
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
            bool bust = bankedThisRound == "0";
            GUI.Label(new Rect(168, 201, 940, 40), bust ? "Bust. The cart is empty." : "Coins banked", headingStyle);
            Panel(new Rect(168, 265, 944, 132), new Color(.06f,.10f,.11f));
            float reveal = Mathf.SmoothStep(0, 1, (Time.unscaledTime - revealedAt) / .28f);
            Panel(new Rect(168,393,944 * reveal,4), bust ? MineGold : MineTeal);
            GUI.Label(new Rect(168, 269, 944, 113), "+" + TownEconomy.PrizeLabel(bankedThisRound), mineScoreStyle);
            GUI.Label(new Rect(168, 430, 940, 42), "Wallet: " + TownEconomy.PrizeLabel(saves.State.coins) + ". Mara trades at the General Store.", textStyle);
            bool canReplay = CanStartMinecartRound;
            string replayLabel = "[1] Choose a new cart  /  " + TownEconomy.EntryWood + " wood";
            if (!canReplay)
            {
                replayLabel = "Need " + TownEconomy.EntryWood + " wood to play again";
                GUI.Label(new Rect(168, 568, 940, 28), "Look for fallen branches near the mine entrance.", smallStyle);
            }
            GUI.enabled = canReplay;
            bool replay = Button(new Rect(168, 506, 488, 55), replayLabel, mineChoiceStyle);
            GUI.enabled = true;
            if (replay)
            {
                DealCarts();
            }
            else if (Button(new Rect(680, 506, 432, 55), "[2] Talk to Eli", mineChoiceStyle))
            {
                BackFromNpc();
            }
            GUI.Label(new Rect(168, 610, 940, 32), "Eli's supply map is unlocked. The three electrical caches are marked on your map.", smallStyle);
        }
    }
}
