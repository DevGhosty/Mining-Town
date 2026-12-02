# Mining-Town
CSS 385 Project, Mining Town Story Based Game

## Browser demo

Run `./scripts/prepare-unity-project.sh /path/to/empty-project` to assemble the demo project from this checkout. Open it with the Unity version in `UnityProject/ProjectSettings/ProjectVersion.txt` and install the Web Build Support module. The demo scene is already enabled for builds.

The **Mining Town WebGL** GitHub Actions workflow runs for pushes to `main` and saves a browser ZIP after every successful build. Set the `UNITY_LICENSE`, `UNITY_EMAIL`, and `UNITY_PASSWORD` repository secrets as described in the [GameCI setup guide](https://game.ci/docs/github/builder/). For publishing, set the `ITCH_GAME` repository variable to the itch.io project slug (for example, `account/mining-town`) and set the `BUTLER_API_KEY` repository secret. The workflow updates the project's `html5` upload channel.

On itch.io, set the project kind to **HTML** and mark the `html5` upload **This file will be played in the browser** after its first push. Preview the game on the itch.io page before sharing the link. Include the audio and sprite credits below on the release page.

## Audio credits

- [Windswept](https://incompetech.com/music/royalty-free/index.html?Search=Search&isrc=USUAN1100757) by Kevin MacLeod (incompetech.com), licensed under [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). The opening excerpt was trimmed to 26 seconds.
- [Forest Ambience](https://opengameart.org/content/forest-ambience) by TinyWorlds (Rick Hoppmann), released under [CC0](https://creativecommons.org/publicdomain/zero/1.0/).
- [A Small Fire Will Do](https://opengameart.org/content/a-small-fire-will-do-calming-loop) by Cal McEachern (Trex0n), released under [CC0](https://creativecommons.org/publicdomain/zero/1.0/).
- [Deep Humidity](https://opengameart.org/content/deep-humidity) by TinyWorlds, released under [CC0](https://creativecommons.org/publicdomain/zero/1.0/). Plays during Lucky Minecart.

## Optional Main Street art

Download [Cainos Pixel Art Top Down – Basic v1.2.3](https://cainos.itch.io/pixel-art-top-down-basic).
In the Unity project that contains the Mining Town prototype, choose **Tools → Mining Town → Import Cainos Art** and select the ZIP. Enter Play Mode to see the terrain and props. The imported files are local to each developer's project under `Assets/MiningTown/Resources/MiningTownCainos`. The original terrain and geometry provide a fallback.

## Player sprite

The explorer's directional idle and walk frames are adapted from [Kettoman's Free Pixel Character Base Pack](https://kettoman.itch.io/free-pixel-character-base-pack-32x32-top-down-farmer-animations), released under CC0 in the download. The atlas is cropped and recolored for Mining Town.
