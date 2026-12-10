# Mining Town residents

Prepare the project using the [repository setup](README.md#browser-demo), open `Assets/MiningTown/Generated/MiningTownDemo.unity`, and press Play. Pick New game or Continue from save. Press **M** to pause, save, or adjust audio. Use **E** to interact, **1–4** to select a reply, and **N** to find a resident. Indoor NPC pins mark the entrance to their building.

| Resident | Where to meet them | Interaction |
|---|---|---|
| Cal, bridge keeper | South end of the river crossing | Bring 12 wood to rebuild the span for 20 Honor. The old mine landing is on the other side. |
| Mara, store owner | Outside the southern General Store, then at the counter inside | Reopen the store for 10 wood. Buy a felling axe for 6 coins. The three mystery slots have no action. After accepting Nora's errand, ask Mara for the free seed envelope in her dialogue. |
| Eli, retired miner | Beside the three carts inside the old mine | Pay 2 wood when picking a cart. Bank the coins, risk another double, or leave them in Eli's care. The first completed round unlocks the electrical supply map, including a bust. |
| Nora, gardener and town clerk | At the old miner's house, then at the south garden after you take her errand | Plant the seed packet together for 10 Honor. Once you have 200 Honor, ask about the town vote and call the election. The ceremony ends back at Nora and the town stays playable. |
| Inez, electrician | Outside the North Power Station | Repair the station, pump house and workshop, collect three electrical parts and bring 8 wood. Closing the circuit lights the town and gives 40 Honor. |

## Lucky Minecart

Each deal shuffles one 1-coin, one 2-coin and one 3-coin prize. A single entry covers the entire round. The wheel uses the same random roll to determine its landing angle and the result. The double chance starts at 80%, drops by ten percentage points after each successful double, and bottoms out at 10%. Bank the current prize to add it to the wallet. A bust empties the current cart.

The arrow keys or WASD move the player in the landing and the shop. Use the numbered choices or mouse during the game. Esc steps back after the wheel has stopped. Leaving mid-round keeps the held prize. An outdoor save retains the prize and odds for a later visit.

## Forestry and the vote

Fallen branches yield 2 wood per pickup. Three windfall spots replenish after one minute. A felling axe lets the player cut the twelve blazed timber trees, each yielding 20 wood once. The closest tree to the General Store is just northwest of the building. The expanded map uses a green tree icon for timber trees. Hover over a marker to see its name.

The vote is available through Nora's dialogue when the player reaches 200 Honor. Residents gather on Main Street, raise their ballots and witness the ledger changing hands. E advances a shot and Esc finishes the ceremony. The elected flag is recorded once per character.

## Project files

Paths are relative to `Assets/MiningTown`.

| File | Contents |
|---|---|
| `Scripts/TownDialogue.cs`, `TownNpcSession.cs`, `TownNpcRules.cs` | Conversations, interaction modes, garden and election requirements. |
| `Scripts/TownEconomy.cs` | Cart fees and odds, coin settlement, axe purchase, timber sites, branch renewal and save validation. |
| `Scripts/MiningTownPrototype.Minecart.cs`, `MiningTownPrototype.MineLanding.cs` | Wheel animation, the underground room and shop inventory. |
| `Scripts/MiningTownPrototype.Forestry.cs`, `MiningTownPrototype.Election.cs` | Harvesting visuals and the town meeting. |
| `Scripts/MiningTownPrototype.Ambience.cs` | Continuous outdoor, river, mine and shop loops with distance-based transitions. |
| `Scripts/SaveData.cs`, `GameRules.cs`, `SaveManager.cs`, `SaveRepository.cs` | Version 6 saves, previous versions, validation, local saves and JSON exchange. |
| `Resources/MiningTownArt`, `Resources/MiningTownAudio` | Illustrated scenery and residents, timber and mining props, and the environmental recordings and effects. |
