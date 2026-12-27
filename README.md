# PPPredictor

A mod that allows you to see how many PP (and rank) you could earn for a specific play.

A list/explanation of all options is available [here](https://github.com/no-1-noob/PPPredictor/wiki/Settings).

### Leaderboards
|Leaderboard|Prerequisite|Note|
|--|--|--|
|[ScoreSaber](https://scoresaber.com/)|ScoreSaber mod installed|PPv3 or Default|
|[BeatLeader](https://beatleader.com)|Beatleader mod installed||
|[HitBloq](https://hitbloq.com)|HitBloq mod installed||
|[AccSaber](https://accsaber.com)|Scoresaber mod installed and AccSaber activated in PPPredictor options|No automatic reload of scores|


![image](https://github.com/user-attachments/assets/37aa8b9c-2617-4db5-a54a-66b5ee46a065)


### ScoreSaber PPv3

PPv3 is selected on the first launch after upgrading. Use the map pool dropdown to switch back to Default. Each mode keeps its own profile, session, personal bests and rankings.

Selecting a ranked difficulty fetches its rating and individual PP curve from ScoreSaber v2. The disk cache lasts 24 hours by default (adjustable from 1 to 168 hours). The mod checks the top 100 at most once per hour per PPv3 profile. The last attempt is saved with the profile. Returning to the menu or reconnecting can still refresh recent scores. A full sync reads history by date and postpones the next top check for one hour. A changed PP value for the same score invalidates the PPv3 map cache and schedules a full score sync. Curves reload on demand. Changes outside the checked scores may go unnoticed until refresh.

The counter uses the map and personal bests available at song start. A missing curve, mismatched maximum score, or unsupported positive-modifier curve leaves the prediction unavailable. Overlay messages keep the ScoreSaber name and add `realmId: 2` for PPv3.

### Counters+ (Optional)

![grafik](https://github.com/no-1-noob/PPPredictor/assets/91905916/e3e008a0-965e-438d-986c-10dabe81ec9d)


 Session
 -----
 Shows you how many ranks and PP you have gained since you reset your session.
 
 PPPredictor
 -----
 Shows how much PP the current map could give you, if you complete it at the selected percentage.
 The displayed values are the following:
 
 Raw PP [Weighted PP]
   - Raw PP: The value of the play at the given percentage 
  - Weighted PP: The PP value this play would add to your Profile

### Stream Overlay

You can use [this](https://mods.no1noob.net/PPPOverlay) website to have a stream overlay.
More infos on how to use it at the GitHub repo [PPPOverlay](https://github.com/no-1-noob/PPPOverlay)

Dependencies
-----
 - Check the release page for your BeatSaber version

Developer
-----
In the main folder of the project execute 
`git submodule update --init --recursive`
in the terminal to initialize the PPPreditor.Core Submodule code.

In the PPPredictor folder create a file `Directory.Build.local.props` with the reference to your BeatSaber installation Path
```xml
<?xml version="1.0" encoding="utf-8"?>
<Project>
    <PropertyGroup>
        <GameDirectory>YOUR_PATH_TO_YOUR_STEAM_FOLDER/Steam/steamapps/common/Beat Saber</GameDirectory>
    </PropertyGroup>
</Project>
```
