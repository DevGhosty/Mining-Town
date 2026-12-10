using UnityEngine;

namespace MiningTown
{
    public sealed partial class MiningTownPrototype
    {
        private static readonly Vector3 SquareCenter = new Vector3(-2f,0,-2.5f);
        private static readonly Vector2[] AssemblySpots =
        {
            new Vector2(-2.1f,-.7f), new Vector2(1.85f,-.7f), new Vector2(-1.2f,-1.72f),
            new Vector2(-.9f,.85f), new Vector2(1.08f,-1.86f)
        };
        private static readonly string[] VoteTitles = { "The town assembles", "Nora reads the tally", "Mayor of Mining Town" };
        private static readonly string[] VoteLines =
        {
            "Cal comes up from the bridge. Mara closes the shop and joins the others at the noticeboard.",
            "Nora opens the town ledger. One by one, the residents raise their paper ballots. She writes your name beside the last tally.",
            "“The motion carries,” Nora says. “Mining Town has a mayor again.” She puts the town ledger in your hands."
        };
        private GameObject electionTableau;
        private Transform townLedger;
        private readonly Transform[] ballots = new Transform[TownDialogue.People.Length];
        private int voteShot;
        private float voteShotAt;
        private bool ElectionPlaying => conversation.Mode == NpcMode.Election;

        private void BuildElectionProps()
        {
            electionTableau = Group("Town vote");
            Transform group = electionTableau.transform;
            if (art != null)
            {
                townLedger = Picture("TownLedger", group, Vector3.zero, .91f).transform;
                townLedger.GetComponent<SpriteRenderer>().sortingOrder = 3;
                for (int i = 0; i < ballots.Length; i++)
                {
                    SpriteRenderer ballot = Picture("Ballot", group, Vector3.zero, .33f);
                    ballot.sortingOrder = 2;
                    ballots[i] = ballot.transform;
                }
            }
            else
            {
                townLedger = Shape("Town ledger",PrimitiveType.Cube,Vector3.zero,new Vector3(.78f,.13f,.41f),timber,group).transform;
                for (int i = 0; i < ballots.Length; i++)
                    ballots[i] = Shape("Ballot",PrimitiveType.Cube,Vector3.zero,new Vector3(.25f,.30f,.04f),cream,group).transform;
            }
            electionTableau.SetActive(false);
        }

        private void BeginElection()
        {
            electionTableau.SetActive(true);
            voteShot = 0;
            voteShotAt = Time.unscaledTime;
            player.position = SquareCenter + new Vector3(.64f,1f,.56f);
            foreach (TownspersonProfile person in TownDialogue.People)
                townspeople[(int)person.Id].gameObject.SetActive(true);
            FrameElection();
        }

        private void FrameElection()
        {
            float progress = Mathf.SmoothStep(0, 1, (Time.unscaledTime - voteShotAt) / 4.7f);
            foreach (TownspersonProfile person in TownDialogue.People)
            {
                Vector2 spot = AssemblySpots[(int)person.Id];
                Vector2 offset = voteShot == 0 && person.Id != Townsperson.Nora ? spot.normalized * (1 - progress) * 2.1f : Vector2.zero;
                int seat = (int)person.Id;
                Vector3 feet = SquareCenter + new Vector3(spot.x + offset.x,.08f,spot.y + offset.y);
                townspeople[seat].transform.position = feet;
                float lift = voteShot == 1 ? Mathf.Clamp01((progress - seat * .12f) * 5f)
                    : voteShot == 2 ? Mathf.Clamp01(1f - progress * 3f) : 0;
                ballots[seat].gameObject.SetActive(lift > 0);
                ballots[seat].position = feet + Vector3.right * .36f + sceneCamera.transform.up * (.94f + lift * .65f);
            }
            Vector3 clerkHand = townspeople[(int)Townsperson.Nora].transform.position + Vector3.right * .22f + sceneCamera.transform.up * .73f;
            Vector3 playerHand = player.position - Vector3.up * .96f - Vector3.right * .22f + sceneCamera.transform.up * .73f;
            townLedger.position = Vector3.Lerp(clerkHand,playerHand,voteShot == 2 ? Mathf.Clamp01(progress * 2f) : 0);
            Vector3 focus;
            if (voteShot == 0)
            {
                sceneCamera.orthographicSize = Mathf.Lerp(6.5f,5.25f,progress);
                focus = new Vector3(Mathf.Lerp(-1.2f,0,progress),0,1.0f);
            }
            else if (voteShot == 1)
            {
                sceneCamera.orthographicSize = Mathf.Lerp(3.55f,3.20f,progress);
                focus = new Vector3(-.32f,0,1.44f);
            }
            else
            {
                sceneCamera.orthographicSize = Mathf.Lerp(3.65f,5.4f,progress);
                focus = new Vector3(.10f,0,.62f);
            }
            sceneCamera.transform.position = SquareCenter + CameraOffset + focus;
        }

        private void AdvanceElection()
        {
            if (voteShot >= VoteTitles.Length - 1) { EndElection(); return; }
            voteShot++;
            voteShotAt = Time.unscaledTime;
        }

        private void EndElection()
        {
            electionTableau.SetActive(false);
            conversation.BackOut(saves.State);
            player.position = StatePosition();
            sceneCamera.orthographicSize = gameplayCameraSize;
            RefreshTownspeople();
            SnapCamera();
        }

        private void DrawElection()
        {
            FramedPanel(new Rect(24,20,450,50), PanelInk);
            GUI.Label(new Rect(42,33,414,28),"MAIN STREET    /    TOWN ELECTION",headingStyle);
            FramedPanel(new Rect(24,533,1232,163), PanelInk);
            GUI.Label(new Rect(38,548,898,46),VoteTitles[voteShot],titleStyle);
            GUI.Label(new Rect(38,604,833,92),VoteLines[voteShot],textStyle);
            if (Button(new Rect(897, 607, 174, 49), voteShot == 2 ? "Return [E]" : "Continue [E]"))
            {
                AdvanceElection();
            }
            else if (Button(new Rect(1081, 607, 160, 49), "Skip [Esc]"))
            {
                EndElection();
            }
        }
    }
}
