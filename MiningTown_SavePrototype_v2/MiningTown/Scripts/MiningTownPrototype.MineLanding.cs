using System.Collections.Generic;
using UnityEngine;

namespace MiningTown
{
    public sealed partial class MiningTownPrototype
    {
        private GameObject mineInterior, counterAxe;
        private Vector3 mineCenter;
        private Vector2 mineWalk;
        private readonly List<SceneryFootprint> mineScenery = new List<SceneryFootprint>();
        private static readonly Rect MineWalkArea = Rect.MinMaxRect(-5.45f, -3.75f, 5.45f, 2.75f);
        private static readonly Vector3 EliAtLanding = new Vector3(.85f,.08f,1.64f);

        private void BuildMineLanding()
        {
            if (art == null && mineCliff.parent != null)
            {
                foreach (MeshRenderer mesh in mineCliff.parent.GetComponentsInChildren<MeshRenderer>(true))
                    if (mesh.name == "Sealed entrance board")
                    {
                        mesh.enabled = false;
                    }
            }
            mineCenter = new Vector3(WorldLayout.MaxX + 48, 0, WorldLayout.MinZ - 74);
            mineInterior = Group("Old mine - first landing");
            Transform room = mineInterior.transform;
            room.position = mineCenter;
            Material dark = Colored(new Color(.068f,.078f,.078f));
            Material floor = Colored(new Color(.29f,.29f,.25f));
            Shader surface = Resources.Load<Shader>(TownArtAtlas.Folder + "ValleySurface");
            if (art != null && surface != null && surface.isSupported)
            {
                floor = TerrainFinish(surface, "Ballast", 4.3f, new Color(.62f, .63f, .59f));
            }
            Shape("Dark cavern", PrimitiveType.Cube, new Vector3(0,-.27f,0), new Vector3(70,.1f,60),dark,room);
            Shape("Landing floor", PrimitiveType.Cube, new Vector3(0,-.09f,0), new Vector3(13.6f,.18f,8.7f),floor,room);
            for (int i = 0; i < 12; i++)
                Shape("Rail sleeper", PrimitiveType.Cube, new Vector3(-2.1f,.035f,-3.9f+i*.65f), new Vector3(1.72f,.07f,.18f),timber,room);
            for (int side = -1; side <= 1; side += 2)
                Shape("Cart rail", PrimitiveType.Cube, new Vector3(-2.1f+side*.54f,.095f,0),new Vector3(.10f,.10f,8.0f),slate,room);
            Shape("Threshold", PrimitiveType.Cube, new Vector3(0,.035f,-3.7f), new Vector3(2.15f,.07f,.54f),timber,room);
            for (int i = 0; i < 3; i++)
            {
                Vector3 cart = new Vector3(-3.38f + i * 1.50f, .07f, 1.95f);
                if (art != null)
                {
                    Picture("OreCart", room, mineCenter + cart, 1.46f);
                }
                else
                {
                    Shape("Ore cart", PrimitiveType.Cube, new Vector3(cart.x, .60f, cart.z),
                        new Vector3(1.22f, .86f, 1.02f), slate, room);
                }
                mineScenery.Add(new SceneryFootprint(cart.x, cart.z, .76f, .64f));
            }
            if (art != null)
            {
                Picture("MineGallery",room,mineCenter+new Vector3(0,.06f,3.82f),13.7f,5.25f);
                Picture("Crates",room,mineCenter+new Vector3(4.56f,.06f,1.26f),1.52f);
                Picture("Boulders",room,mineCenter+new Vector3(-5.15f,.05f,1.4f),2.22f);
                Picture("LampLit",room,mineCenter+new Vector3(2.35f,.06f,1.95f),.92f,2.25f);
                Picture("Barrel",room,mineCenter+new Vector3(5.51f,.05f,.66f),.85f);
                mineScenery.Add(new SceneryFootprint(4.56f, 1.26f, .77f, .51f));
                mineScenery.Add(new SceneryFootprint(-5.15f, 1.4f, .93f, .59f));
                mineScenery.Add(new SceneryFootprint(2.35f, 1.95f, .30f, .30f));
                mineScenery.Add(new SceneryFootprint(5.51f, .66f, .47f, .43f));
                counterAxe = Picture("FellingAxe",shopInterior.transform,
                    shopCenter + new Vector3(-1.16f,.08f,1.00f) + sceneCamera.transform.up * 1.26f,.83f).gameObject;
                counterAxe.GetComponent<SpriteRenderer>().sortingOrder = 2;
            }
            else
            {
                Shape("Stone face",PrimitiveType.Cube,new Vector3(0,1.22f,4),new Vector3(13.6f,2.55f,.7f),stone,room);
                counterAxe = Group("Felling axe on counter",shopInterior.transform);
                counterAxe.transform.localPosition = new Vector3(-1.16f,1.16f,1.25f);
                Shape("Haft",PrimitiveType.Cube,Vector3.zero,new Vector3(.1f,.1f,.72f),timber,counterAxe.transform);
                Shape("Axe head",PrimitiveType.Cube,new Vector3(.12f,0,.27f),new Vector3(.34f,.12f,.20f),slate,counterAxe.transform);
            }
            mineInterior.SetActive(false);
        }

        private bool NearMineTable => mineWalk.y >= -.35f && mineWalk.x >= -4.15f && mineWalk.x <= 2.3f;
        private bool NearMineDoor => mineWalk.y <= -2.72f && Mathf.Abs(mineWalk.x) < 1.45f;

        private void UseMineLanding()
        {
            if (NearMineTable)
            {
                TalkTo(Townsperson.Eli);
            }
            else if (NearMineDoor)
            {
                BackFromNpc();
            }
        }

        private void DrawMineLanding()
        {
            FramedPanel(new Rect(32,28,388,82), PanelInk);
            GUI.Label(new Rect(50,39,356,35), "Old Mine Landing", titleStyle);
            GUI.Label(new Rect(50,78,354,23), "Wallet  " + TownEconomy.PrizeLabel(saves.State.coins) + "      Wood  " + saves.State.wood, smallStyle);
            WorldLabel(mineCenter + EliAtLanding + sceneCamera.transform.up * 1.95f, "ELI  /  LUCKY MINECART");
            FramedPanel(new Rect(32,616,1216,74), PanelInk);
            string prompt = NearMineTable ? "[E] Talk to Eli by the ore carts" : NearMineDoor
                ? "[E] Return to the north bank" : "Walk up to the ore carts to meet Eli.";
            GUI.Label(new Rect(53,633,660,44), prompt, headingStyle);
            if ((NearMineTable || NearMineDoor) && Button(new Rect(739,631,205,42), "Interact [E]")) { UseMineLanding(); return; }
            if (Button(new Rect(969, 631, 255, 42), "Back outside [Esc]"))
            {
                BackFromNpc();
            }
        }

        private void DrawStock()
        {
            ScreenShade(.66f);
            FramedPanel(new Rect(184, 82, 912, 435), PanelInk);
            Panel(new Rect(184,82,912,4),MineGold);
            GUI.Label(new Rect(219,111,565,46),"Mara's General Store",titleStyle);
            GUI.Label(new Rect(219,164,670,31),"COUNTER STOCK     /     Wallet  " + TownEconomy.PrizeLabel(saves.State.coins), headingStyle);
            FramedPanel(new Rect(219,216,842,163), Charcoal);
            if (art != null)
            {
                Sprite sprite = art["FellingAxe"];
                Rect uv = sprite.rect;
                uv = new Rect(uv.x/sprite.texture.width,uv.y/sprite.texture.height,uv.width/sprite.texture.width,uv.height/sprite.texture.height);
                GUI.DrawTextureWithTexCoords(new Rect(247,235,91,112),sprite.texture,uv);
            }
            GUI.Label(new Rect(367,238,400,38),"Felling axe",titleStyle);
            GUI.Label(new Rect(367,283,420,72),"Fell a marked timber tree in one chop. Each tree yields " + TownEconomy.TimberYield + " wood.",textStyle);
            bool canBuy = TownEconomy.CanBuyAxe(saves.State,out string reason);
            GUI.enabled = canBuy;
            bool buy = Button(new Rect(808,255,230,67), saves.State.ownsAxe ? "Owned" : "[1] Buy  /  " + TownEconomy.AxePrice + " coins");
            GUI.enabled = true;
            if (buy)
            {
                saves.ChangeTown(TownAction.BuyAxe);
            }
            GUI.Label(new Rect(219, 411, 593, 72), canBuy ? "Eli accepts fallen branches as the entry fee at the old mine." : reason, textStyle);
            if (Button(new Rect(834, 423, 227, 54), "Back to Mara [Esc]"))
            {
                BackFromNpc();
            }
        }
    }
}
