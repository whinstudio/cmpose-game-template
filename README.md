# UnityBase

A Unity 6 (6000.3.25f1) starter for Android and iOS games: URP, VContainer + UniTask, uGUI with TextMeshPro,
Boot → Menu → Game scenes, settings, pause, deep links, review requests, update checks and a sample feature module.

## Open

Open the folder with Unity Hub using editor **6000.3.25f1** (Android Build Support and iOS Build Support modules).

## Layout

- `Assets/_Project/Core/` — logging, scene loading, presenters, the root DI scope, and the core modules:
  Preferences, Audio, Haptics, Lifecycle (pause), DeepLink, About, Review, Update, Localization (string tables)
- `Assets/_Project/App/` — the Boot, Menu and Game scenes' scopes and screens (Settings, pause, the
  "Start here" guide)
- `Assets/_Project/Render/GameRig.prefab` — the Game scene's camera and lights
- `Assets/_Project/Features/Sample/` — a feature module (Domain, Presentation, Installer); copy it to start a new one
  (each module's panel fills the Game screen; with more than one module the screen scrolls between them). The Game
  scene has a full-screen `RaycastSurface` (on `Modules/Viewport`) behind the module panels, so taps on empty space
  never reach the world; for world touches (a `PhysicsRaycaster` on the camera) turn off that surface's
  `raycastTarget` (empty space then no longer drags the module scroll), or read world touches from the Input System
  directly instead of through the UI's EventSystem
- `Assets/_Project/Tests/` — EditMode and PlayMode tests (Window → General → Test Runner)
- `Assets/Plugins/Android/CmposePlay.androidlib/` — a small Android library that calls Google Play's in-app review
  and update APIs

## What is in the box

- **Menu:** a top bar (the currency's pill on the left, shown by the economy, see "Economy", with a round "+" at its
  right end while the shop can show; the settings gear in the right corner, as tall as the pill), the title or your
  logo in the top third (at most 80 % of the width), and at the bottom one centred row of round feature buttons, each
  with a one-line label under it, right above a big breathing Play (70 % of the width). Further games' smaller Play
  buttons sit side by side above the row, the features' rows (best score, shop) above them. Turned to landscape, the
  title or logo stands on the left with the features' rows and the further games under it, the row and Play bottom right.
  **Settings** is one card, in the menu and from the pause menu: switches for music, sound effects and vibration, a
  Language row when the game has more than one language (its list opens in the card, "Device language" first), Remove
  ads as the one main button while it can be bought, then a grid of equal buttons (Restore, Sign in, Ad choices,
  Support, Rate us, Credits: only the ones that apply), and the privacy and terms links with the version at the
  bottom; Close is the X at the top right. Credits shows `Assets/_Project/Resources/Credits.txt` (plain
  text, as written, in a scrolling screen), then the open-source licences. The template ships without that file: with
  no file, or a blank one, there is no Credits button. In landscape the card puts its rows and
  buttons side by side. Every text stays on one line in every language; the card follows the mobile UI rules below,
  and EditMode tests hold them. Settings are saved with
  PlayerPrefs. While room is kept for the ads banner at the top of the menu (from before the ad loads, so nothing
  moves when it arrives), the top bar moves down one button height more, so no button sits next to the ad. Add a
  feature's button to the row (up to three per side; the `MenuSide.Left` ones come first, then the `Right` ones, each
  side in the order added; a button you hide with `SetActive(false)` leaves no gap) with `IMenuSideButtons` (the
  menu's `MenuView`):

  ```csharp
  var gift = sides.AddSideButton(MenuSide.Left, giftIcon, "mygame.gift", OpenGift);  // a white glyph sprite, a caption key
  gift.SetBadge(MenuBadge.Timer, "2:59:41");  // or MenuBadge.Dot (ready), MenuBadge.Ad (a rewarded ad), MenuBadge.None
  ```

  The currency's pill is `IMenuCoins` (the economy writes it): `SetCoins(count, mark)` (null hides it) and
  `ShowBuy(shown)`, the shop's "+" mark (the economy shows it while the shop can show).
- **Game:** a pause button at the top right opens Resume / Settings / Menu; the game also pauses (without the
  panel) when the app goes to the background. The "Start here" panel shows only in the Unity Editor (never in a
  player build) until you press "Got it". The sample's Complete button is a positive moment for review requests. The sample also counts how many times Complete was
  pressed and keeps the count across restarts.
- **Buttons** play a click sound and a light vibration (vibration on devices only).
- **Legal and support links:** set `privacyUrl`, `termsUrl` and `supportUrl` (https or mailto) in
  `Assets/_Project/Core/About/AppConfig.asset`; a blank URL hides its link or button.

## Look: style family, fonts and the UI kit

Every screen is drawn in one **style family**: a palette, a pair of fonts (a display font for titles and the Play
button, a body font for text and, in bold, the other buttons' labels), a corner radius, a surface (Flat, Soft shadows
or Raised), a motion profile (Calm, Snappy or Bouncy), a background (Solid, Gradient or Pattern), post-processing
and the game world's colours. The applied family lives in `Core/Presentation/Resources/Theme/Style.asset` and
`Light.asset`; the six families (`bright`, `neon`, `pastel`, `bold`, `nature`, `clean`) are described in
`.cmpose/themes.json`. The bundled fonts (SIL Open Font Licence, in `Core/Presentation/Fonts`) carry every letter of
the five languages; only the applied family's two fonts enter a build.

Build your own screens with the kit in `Core/Presentation/Kit` instead of plain uGUI parts, so they follow the family:
```csharp
// variants: Primary, Secondary, Icon, Play, Danger, Close
var play = KitFactory.Button(parent, "Start", KitButtonVariant.Play);
var shop = KitFactory.Button(parent, "Shop", KitButtonVariant.Secondary, sprite); // a glyph at its left
var reset = KitFactory.Button(parent, "Reset", KitButtonVariant.Danger);   // red: deletes something, alone on its card
var card = KitFactory.Card(parent, "Card");      // also Sheet, Switch, Slider, Segmented, Badge, CountUp, Decor
var close = KitFactory.Button(card.transform, "Close", KitButtonVariant.Close, KitSprites.Close); // a round red X
uiBinder.BindTree(card.gameObject);
```
Buttons spring when pressed, panels slide and fade in (`KitScreens.Show`), and all of it runs on unscaled time, so it
also plays while the game is paused. Every text needs a `ThemedText` (its font role) and every image a
`ThemedGraphic` (its colour role); the EditMode `UiCoverageTests` check the template's screens for both. A tall display
font (Baloo 2, in `bright` and `pastel`) may shrink a text a little to fit its box, so code that sizes a text after
binding it sets `fontSizeMax` as well as `fontSize`.

On a modal's or a bottom sheet's panel (`KitSheet`) only texts named `Title` or `Subtitle` and big numbers (the
`Display` role) keep the display font; its other `Title`-role texts become bold body text, so name a card's heading
`Title` to keep it in the display font. Outside the `clean` family modals are framed in the Primary colour and buttons
are raised pills, like a store casual game's; `clean`, and a skin that dresses the buttons and panels in sprites, keep
their own shapes.

Use `Danger` for a button that deletes something (a reset), on a card without another strong button: beside a
card's primary it is a second one, and a skin draws it with its Primary sprite. Menu stays `Secondary`, on Pause too.
Both `Danger` and `Close` are red in every family. In those framed (chunky) families a
`Title` placed directly under a framed sheet's `Content` (or directly under a column card such as settings) sits on a
Primary band at the top of the frame, in OnPrimary with a dark outline, and the Surface panel starts below it: keep the
first row under the title at least `KitLayout.Gap` lower than the band. Any other text, control or picture on the band
(the card's own Close X aside) leaves the card unbanded, as in `clean`. When code shows or hides something near the
title without the card resizing, call `KitCard.RefreshBand()`. A card's way out is the round X (`KitButtonVariant.Close`)
at its top right corner: a `KitLayout.MinTouch` square anchored to that corner, its centre 30 units inside it, kept out
of the card's layout (`LayoutElement.ignoreLayout`), so it overhangs the card by about 33 units; give the card's
`KitFitScale` a margin of at least that overhang plus `KitLayout.Gap` so the X stays clear of the screen's edges.

Screens follow the template's mobile UI rules: controls touched over at least 48 dp (126 units on the 1080-wide
reference canvas), content in the safe area, at most one main button per screen (and on each card: Pause, the end
cards), a card's buttons one size, Close as an X at the top right, secondary buttons in a grid of equal cells
(`KitButtonGrid`, an odd last one as wide as the others), and texts on one line, each group of them (titles, row
labels, buttons, footer) at one shared size (`KitTextGroup`). A translation too long for its group's smallest size is
shortened, the layout stays. EditMode tests check each of these rules.

Your game's own look goes on top of the family. Put a title logo at `Assets/_Project/Resources/Branding/title-logo.png`
(imported as a Sprite, transparent) and the menu and the boot screen show it instead of the title text; a picture at
`Branding/menu-background.png` (Compass puts a still of your game there) covers the menu's background in place of the
drifting shapes. Unity scales it down and blurs it when it imports the file, and the menu always darkens it, skin or
not, so the logo and the buttons stand out over it. A designed menu background from `GameSkin.json`
(`backgrounds.menu`) is shown as drawn, under the skin's `scrim` colour or a light dim.
`Resources/GameSkin.json` can give the boot screen a brand colour behind the logo
(`{"version":1,"brand":{"background":"#RRGGBB"}}`) and dress the buttons and panels in sprites of your own. Leave the
files out and the screens keep the family's look.

<!-- cmpose:multiLang -->
## Texts and languages

Every text on screen comes from a string table: `Resources/Strings/<language>/*.json` files with flat
`{"key": "text"}` objects (the core's in `Core/Localization`, the sample's in `Features/Sample`, translations in
`Core/Language`). A `LocalizedText` next to a TextMeshPro text names its key; an empty key means code writes the
text. In code, `ILocalizer.Get("key", args)` formats `{0}`-style arguments. English (`en`) is always there; the
game also ships Turkish, French, Spanish and Italian. The first launch picks the device language when it is one
of these, English otherwise; Settings → Language changes it (saved as `lang.code`; "Device language" forgets
the choice, so the game follows the device again). To add a language, copy the
`en` files of every module to a new folder (for example `de`), translate the values and add it to
`LanguageSelector.Supported`.
<!-- /cmpose:multiLang -->

## Colours

Colours come from a palette (`Resources/Theme/Light.asset`), one colour per role: background, surface, primary,
on-primary, text, muted text, track, scrim, accent, on-accent, success, danger and the rest of `ThemeRole`. A
`ThemedGraphic` gives an image or text its role, a `ThemedCamera` clears with the background.

<!-- cmpose:saveSystem -->
## Saving game state

`ISaveStore` keeps one file per slot under the app's data folder:
```csharp
public static readonly SaveSchema<Progress> Schema = new SaveSchema<Progress>("progress", 1);
var progress = store.Load(Schema) ?? new Progress();   // null: nothing saved yet, or unreadable
store.Save(Schema, progress);
```
`Progress` is a `[Serializable]` class (`JsonUtility`). Writes are atomic (a crash keeps the previous save) and the
previous save stays as a backup. When the data's shape changes, raise the version and pass an `ISaveMigration`
for each step (`From`, `To`, a function on the data JSON); a save from a newer version of the game is not loaded.
On Android the data folder is internal storage; saves an earlier build kept in external storage are moved there once,
on the first launch after the update.
Preferences (sound, vibration, language) stay in `IPreferences`. The save system and its tests are in `Core/Save/`.
<!-- /cmpose:saveSystem -->

<!-- cmpose:network -->
## Network

With the network flag the game has a small JSON client:

```csharp
public sealed class LeaderboardPresenter
{
    private readonly IApiClient api;

    public LeaderboardPresenter(IApiClient api) => this.api = api;

    public async UniTask<int?> TopScoreAsync(CancellationToken cancellation)
    {
        var result = await api.GetJson<TopScore>("scores/top", cancellation);
        if (!result.IsSuccess) return null;   // result.Error.Kind: NoConnection, Timeout, Http, Parse, Cancelled
        return result.Value.Score;
    }
}
```

- The base URL is in `Assets/_Project/Core/Network/ApiConfig.cs`: `DebugBaseUrl` (editor and development builds) and
  `ReleaseBaseUrl`. Requests time out after 15 seconds.
- `IRemoteImageLoader.LoadAsync(url)` downloads a texture and keeps the last 32 in memory; do not destroy what it
  returns.
- The sample's Game screen shows a GitHub user card (`users/octocat`) with Retry; replace it with your own API.
- With the network inspector flag, development builds show a small **NET** button: the last 50 requests with their
  status, time, headers (Authorization hidden) and the start of the body. Release builds and Compass capture runs
  never show it.
<!-- /cmpose:network -->

<!-- cmpose:purchases -->
## Shop and purchases

With the purchases flag the game has a shop (RevenueCat): **Remove Ads**, a one-time purchase that turns the banner and
the full-screen ads off and makes "Continue" free, and, with an economy, coin packs the player may buy again and again
(the shop's rows come from the `shop` section of `GameEconomy.json`: a full shop with a starter pack, a no-ads bundle,
three packs and six coin packs, or a simple one with Remove Ads and four coin packs). The menu's Shop button, a tap on
the coin counter, the booster offer's "not enough" moment and Settings → Remove Ads open it; Restore purchases is at its
bottom. Ask `IPurchases` (inject it) whether Remove Ads is on:

```csharp
if (purchases.IsPremium) { /* no forced ads */ }
purchases.Changed += Refresh;   // after a purchase, a restore or RevenueCat's own update
```

Open the shop from your own button with `IShop.Show(ShopSource.Menu)` while `IShop.CanShow` (purchases available and a
row left to sell). Bought coins and boosters reach the wallet once per store transaction, a one-time row's once per
wallet (`ShopGrants`). The shop in `Assets/_Project/Features/Shell/Purchases` shows the flow; redraw it for your game.

The template uses RevenueCat's **Test Store** key: development builds (`tools/unity.sh android . out.apk --development`,
or Development Build in Build Settings) list test packages and complete test purchases without a store account. Release
builds and the editor keep purchases off.

Before you send the game to the stores:
1. In RevenueCat, create the project's App Store and Google Play apps, the products (ids as in `ShopProducts`:
   `remove_ads`, `starter_pack`, `no_ads_bundle` one-time; `bundle_1..3`, `coins_1..6` consumable), the `premium`
   entitlement (`remove_ads` and `no_ads_bundle` unlock it) and an offering named `shop` (`PurchasesConfig.ShopOffering`;
   without it the current offering is used) whose package ids are the product ids.
2. Put the public SDK keys in `Assets/_Project/Core/Purchases/PurchasesConfig.cs` (`ApiKeyApple`: `appl_…`,
   `ApiKeyGoogle`: `goog_…`) and the entitlement id in `PremiumEntitlement`.
3. Build a release and check the log: `CMPOSE_PURCHASES available=true`.
<!-- /cmpose:purchases -->

<!-- cmpose:ads -->
## Ads

With the ads flag the game shows Google AdMob ads: a banner, interstitials and rewarded ads. The shell shows the
interstitial after its game-over or level card (the pacer may skip it); game code never calls `ShowInterstitialAsync`
or `ShowBreakAsync` (`AdCallSitesTests` fails the build's tests otherwise). For the rest, inject `IAds`:

```csharp
var result = await ads.ShowRewardedAsync(token);   // Rewarded or Granted: give the reward
ads.ShowBanner();                                  // and ads.HideBanner()
```

`ShowBanner` keeps the banner's room at the top of the screen at once, before the ad loads, so the screen does not
move under the player's finger when it arrives; the room goes with `HideBanner`, premium or a run without ads.
`HoldBanner(true)` hides the banner under a window over the menu and keeps its room; `HoldBanner(false)` shows it
again.

At start the game asks for consent with Google's UMP form where the law requires it, then (iOS) shows the App
Tracking Transparency prompt; Settings → Ad choices reopens the form where it applies. Premium players
(purchases flag) see no forced ads (no interstitial, no banner); rewarded ads stay opt-in and Continue is free. Compass capture runs (flag file
`compass-autoplay` or `compass-capture`) skip consent entirely.

The template uses Google's **test** IDs, which show test ads in every build. Before you send the game to the stores:
1. In AdMob, add the Android and iOS apps with a banner, an interstitial and a rewarded ad unit each; set up the
   consent message (Privacy & messaging) and, for iOS, the IDFA explainer.
2. Put the App IDs in `Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset` (`adMobAndroidAppId`,
   `adMobIOSAppId`) and the ad unit IDs in `Assets/_Project/Core/Ads/AdsConfig.cs`.
3. Build a release and check the log: `CMPOSE_ADS available=true` and no "test IDs" warning.
<!-- /cmpose:ads -->

<!-- cmpose:leaderboards -->
## Leaderboards and achievements

With the leaderboards flag the game has a high-score board and achievements on Google Play Games (Android) and Game
Center (iOS). Inject `IGameServices`:

```csharp
await gameServices.SubmitScoreAsync(score, token);   // keeps your best and sends it once the player is signed in
await gameServices.UnlockAchievementAsync(AchievementKeys.FirstCompletion, token);
await gameServices.IncrementAchievementAsync(AchievementKeys.TenCompletions, 1, token);
await gameServices.ShowLeaderboardAsync(token);      // asks the player to sign in first; ShowAchievementsAsync too
```

Nothing here throws or waits for the network: at start the game only signs in silently, and anything you report
while the player is signed out or offline is kept and sent at the next sign-in. Settings → Sign in shows while the
player is signed out and signs them in. The template ships **placeholder** IDs, so the service stays off (Settings has
no Sign in) until you set your own. Before you send the game to the stores:
1. Google Play Console → Play Games Services: set up the game (link your app and its signing SHA-1), add a
   leaderboard ("larger is better") and two achievements (one standard, one incremental with 10 steps), publish them.
2. App Store Connect → your app → Game Center: enable it, add the same leaderboard ("high to low") and the two
   achievements (the incremental one reports progress as a percentage).
3. Put the six IDs in `Assets/_Project/Core/Leaderboards/LeaderboardsConfig.cs` and the Android app id (the Play Games
   project number) in `Assets/_Project/Core/Leaderboards/Plugins/Android/CmposeGames.androidlib/src/main/res/values/games-ids.xml`.
   iOS signing needs a team with the Game Center capability; the build adds the entitlement for you.
4. Build a release and check the log: `CMPOSE_GAMES available=true signedIn=true` and no "placeholder IDs" warning.
<!-- /cmpose:leaderboards -->

<!-- cmpose:insights -->
## Crash reports and analytics

With the insights flag the game sends crash reports to Firebase Crashlytics and events to Google Analytics for
Firebase. Native crashes, C# exceptions (as non-fatal reports with their C# stack) and, as breadcrumbs, the errors and
warnings logged before them reach Crashlytics without any code. For the rest, inject `IInsights`:

```csharp
insights.LogEvent("level_complete", new Dictionary<string, object> { ["level"] = 3 });
insights.SetUserId(playerId);              // an id your game owns, never an email or a name
insights.RecordException(exception);       // an exception you caught but still want to see
insights.Log("Opened the shop");           // a breadcrumb shown with the next report
```

Never put player data (names, emails, tokens, receipts) in events, parameters, ids or log lines. Firebase starts when
Unity starts the game, so a crash before that is not reported. Release builds report C# frames with their class and
method, without file and line.

The template ships no Firebase project, so insights stay off (`CMPOSE_INSIGHTS available=false`; a release build logs
`Insights off: add google-services.json / GoogleService-Info.plist (see README)`) until you add yours:
1. In the Firebase console, create a project (or use one you have), add an Android app with your package name and an
   iOS app with your bundle id, and turn on Crashlytics and Google Analytics.
2. Download the two config files and put them in `Assets/Firebase/` (create the folder):
   `Assets/Firebase/google-services.json` and `Assets/Firebase/GoogleService-Info.plist`. Nothing else to set: the
   Android build turns the json into the resources Firebase reads, and the iOS build copies the plist into the app and
   adds Crashlytics' symbol upload. The files are not git-ignored. Their API key is an identifier Firebase expects in
   the app, not a password, but restrict it in the Google Cloud console (APIs & Services → Credentials: your apps
   and the Firebase APIs only) and follow your team's rules on committing it.
3. Build a release and check the log: `CMPOSE_INSIGHTS available=true` and no "Insights off" warning.

To see a test crash, throw from a button of your own (`throw new InvalidOperationException("Test crash")` gives a
non-fatal report; `UnityEngine.Diagnostics.Utils.ForceCrash(ForcedCrashCategory.AccessViolation)` a native crash),
then open the game again: Crashlytics sends a report at the next start, and the console shows it within a few minutes.
On iOS use a device or a signed simulator build (an unsigned one cannot send), and a Release build: Debug builds make
no dSYM, so Crashlytics holds their native crashes as "missing dSYM".

**Consent.** Crash reports and analytics are off when the game starts. With the ads flag they wait for the player's
answer to Google's consent form and follow it (a player who refuses gets neither, even though non-personalised ads
may still show), also when the player changes it later in Settings → Ad choices: withdrawing turns both off again.
Without the ads flag they are on from the start. Nothing is captured while they are off.
Crash reports the device kept while they were off are deleted when the player refuses or withdraws, so they are never
sent.
`insights.SetCollectionEnabled(false)` turns
both off (for a setting of your own; the template does not remember it, so call it at every start), `true` turns
them on again.

**Native symbols (Android).** Crashlytics needs the game's native symbols to show IL2CPP native crashes readably.
In Build Profiles → Android set Debug Symbols to Level Public and Format Zip, so the build writes a `.symbols.zip`
next to the APK or AAB; unzip it and upload the folder with the [Firebase CLI](https://firebase.google.com/docs/cli):

```bash
firebase crashlytics:symbols:upload --app=<Android app id from google-services.json: mobilesdk_app_id> <unzipped symbols folder>
```

iOS release builds upload their dSYMs during the build.

**Store forms.** Declare what Firebase collects, following Firebase's own lists
([Google Play](https://firebase.google.com/docs/android/play-data-disclosure),
[App Store](https://firebase.google.com/docs/ios/app-store-data-collection)):
- Google Play → Data safety: App info and performance (crash logs, diagnostics), App activity (app interactions) and
  Device or other IDs; collected, not shared, for analytics and app functionality.
- App Store Connect → App Privacy: Crash Data, Performance Data and Other Diagnostic Data (Crashlytics), Product
  Interaction and Device ID (Analytics); used for analytics and app functionality, not for tracking, and linked to the
  player only when you call `SetUserId`.
<!-- /cmpose:insights -->

## Showcase or blank

The cmpose generator (`game_generate`) makes two kinds of project from this template. **Blank** gives you the menu, settings and the
`Features/Sample` screen to start your own game from. **Showcase** gives you a small playable game instead, picked by
the render: with the 2D render a tap-to-jump endless runner (`Features/Showcase/Runner2D`), with the 3D render a
three-lane endless track (`Features/Showcase/Track3D`: swipe to change lanes, tap to jump over gaps, dodge the blocks,
collect gems). Both come with a game-over panel and best score, and, with the matching flags, a rewarded "Continue"
(ads; free with Remove Ads), a Shop button that opens the shop (purchases; Remove Ads also paints the runner or
the ball gold), a leaderboard and achievements (leaderboards) and run totals (save system). Each game's rules are plain
C# in its `Domain` folder (`RunnerSimulation` with `RunnerConfig`, `TrackSimulation` with `TrackConfig`), drawn by
`RunnerWorldView` or `TrackWorldView`; replace them with your game and keep the shared parts in
`Features/Showcase/Common`, which talk to any game through `IShowcaseRun`.

## Game shell

The Game scene (blank kind) carries the standard parts of a game screen, so a game never draws them itself: the HUD (the
score counting up, "Best: n" or "Level n", an optional counter pill for coins or lives, short toasts like "Perfect!"),
a "Tap to start" hint and the end cards. Game code asks for `IGameShell` (`Features/Shell/GameShell`) in its presenter:
```csharp
shell.Begin(ShellMode.Endless);          // or ShellMode.Levels (needs the save system)
shell.ShowStartHint();                   // hide it with HideStartHint() on the first touch
shell.SetScore(score);                   // counts up; SetBest(best), SetCounter(coins), Toast("shell.perfect")
var choice = await shell.ShowGameOver(score, best, newBest);   // Retry, Menu or Continue
```
The game acts on the choice: Retry starts a new run, Menu loads the menu, Continue revives the run (offered once per
run, only while a rewarded ad is ready or for premium players; ads part; a card without it is that much shorter). The
score and "Best" stand on a plate in the theme's Surface colour, so they read over a dark or a light scene alike. Level games call
`shell.CompleteLevel(level, stars)` and then `ShowLevelComplete(level, stars, reward)` (the stars, 0–3, land one by
one and the reward counts up; Next or Menu) or `ShowLevelFailed(level)` (Retry, Continue or Menu); `CurrentLevel` is
the level to play and the menu's Play button reads "Level n" once the level flow has begun. Progress and stars are kept
in the save slot `levels`, so the level flow needs the save system: without it `Begin(ShellMode.Levels)` throws in the
editor and falls back to the endless HUD on a device. With ads, a finished run or level is a natural break for an
interstitial. Every card opens and animates while the game is paused, and logs one
`CMPOSE_RUN_END result=<game-over|level-complete|level-failed>` line as it opens (in release builds too), so a tool
driving the game can tell that a run has ended. The shell's texts are in
`Features/Shell/GameShell/Resources/Strings`.

## Economy

A game with `Assets/_Project/Compass/Resources/GameEconomy.json` (Compass writes it) has a currency, boosters and the
extras its planner chose (`Features/Economy`); without the file none of this shows and the template behaves as before.
The template gives the infrastructure; the economy itself is designed for each game:

- **The currency** is the game's own: any English name, a colour and an optional icon
  (`"currency":{"name":"acorns","color":"#B5651D","icon":"Art/game-icons/currency"}`). Its name in each language is
  `economy.currency.name` in the game's tables (the file's name until then); it is drawn in its own colour whatever the
  theme, as its icon or, without one, a disc with the name's first letter. The menu shows it at the top left, the
  Game scene's counter pill with its icon, every price next to it. Texts take the name as an argument and never add a
  suffix to it ("80 acorns", "You have 100 acorns", "Acorns: not enough"; Turkish "Sende: 100 palamut").
- **Extras**, 0 to 3 (`"extras":[{"id":"daily","kind":"supply"},{"id":"scratch","kind":"custom"}]`, absent: none). Three
  are ready-made and only need their section of values in the file: **Supply** (`supply`, left side of the row: free currency
  every few hours, then a short ladder of ad rows that resets at local midnight), **Daily** (`login`, left: the 7-day
  login bonus; a missed day starts again at day 1) and **Spin** (`wheel`, right: the lucky wheel, free every few runs
  or won levels, a few more spins a day for an ad; "i" lists every slice's odds). A `custom` extra is the game's own
  code (a scratch card, a chest, a collection book), written on the helpers below.
- **Shop** (`"shop":{"kind":"simple","rows":[{"id":"remove_ads","usd":4.99},{"id":"coins_1","usd":0.99,"coins":120}]}`,
  absent: Remove Ads only): what the game sells, in order. `full` games get the Starter Pack, Remove Ads, the No Ads
  Bundle, three bundles and six coin packs; `simple` ones Remove Ads and four coin packs. Each row is a store product
  (`remove_ads`, `starter_pack`, `no_ads_bundle`, `bundle_1..3`, `coins_1..6`) with the coins and boosters it pays;
  `usd` is only for opening the store products, the game shows the store's own price.

The badges show a red dot when something can be taken, a video mark when only an ad can, and the countdown while
waiting.

Game code earns the currency and applies boosters; the windows (the booster offer, the pre-run picker) come with the
template:

```csharp
economy.Earn(10);                                            // IEconomy: currency collected, a level's reward
var chosen = await boosters.ChooseForRunAsync(token);        // IBoosters: the preRun boosters the player took (or none)
boosters.Used += id => { if (id == "bomb") ClearAround(); };  // an inRun booster's HUD button was pressed and paid
```

A booster in stock is used at once; otherwise its window offers it for the currency (its price next to the currency's
icon, enabled while the amount reaches it) or for a rewarded ad (once per booster per run, used at once, never
stocked); with neither it says the currency is not enough. A rewarded ad that is not ready, closed early or fails gives
nothing. Ads give currency only through an extra (the supply's ad rows, the wheel's ad spins, a custom extra's ad), and
every rewarded ad counts towards the daily cap. With the purchases flag the shop's coin packs and bundles
(`GameEconomy.json` `shop` rows) pay their coins and boosters once per store transaction, also when the app closed
mid-purchase; a restore brings back Remove Ads but never pays a bundle again. During a Compass capture run
(`CompassAutoPlay`) no economy window opens, no ad is asked for and no booster is used.

### Writing a custom extra

A custom extra (`"kind":"custom"`) is plain C# over the template's parts, in the game's own code:

```csharp
// The menu scope: its round button (after the ready extras', on the left side while it has room)
var button = extraButtons.AddExtraButton("scratch", icon, () => windows.OpenExtra(scratchContent));  // IEconomyExtraButtons
button.SetBadge(MenuBadge.Dot);                                           // or Timer / Ad / None, kept up to date by you

// Its window: IEconomyExtraContent fills the economy's frame (title economy.extra.<id>.name, the corner X, banner
// hidden, never during an AutoPlay run)
public void Show(RectTransform parent, IEconomyExtraFrame frame) { /* KitFactory parts under parent */ }

// State that survives restarts (saved with the wallet): numbers and short JSON per extra
var values = extrasStore.For("scratch");                                  // IEconomyExtrasStore
var cards = new DailyCounter(values, "cards", 3, clock);                  // three cards a day, reset at local midnight
var free = new Cooldown(values, "free", TimeSpan.FromHours(4), clock);    // a free one every four hours
var streak = new Streak(values, "days", 7, clock);                        // consecutive days, 1..7 then 1 again
var prize = WeightedPick.Pick(prizes, p => p.Weight, random);             // and WeightedPick.Odds: show the odds

// A reward for an ad: only through IEconomyAds, inside the frame's busy state
frame.Busy = true;
var watched = await economyAds.ShowRewardedAsync(frame.Token);
frame.Busy = false;
if (watched && cards.TryUse()) economy.Earn(25);
```

Rules: an extra that gives currency or boosters for an ad is limited per day (`DailyCounter`) and uses only
`IEconomyAds`; nothing random is sold for real money, and an extra with random rewards shows their odds; the clock
helpers never pay twice when the device's clock is turned back. Name the extra in every language
(`economy.extra.<id>.name`) and test it in EditMode (NUnit category `CompassEconomy`, its id in the test's name: its
reward and its limit).

Name the currency and each booster in every language: `economy.currency.name`, `economy.booster.<id>.name` and
`economy.booster.<id>.desc` in `Resources/Strings/<language>/` (en, tr, fr, es, it); `EconomyStringsTests` fails while
one is missing. Icons are white glyphs under `Resources/Art/game-icons/`: a booster's is drawn in the theme's colours
(without one it shows a circle with its name's first letter), the currency's in its own colour. The windows' texts are
in `Features/Economy/Resources/Strings`.

## Game world: presentation and juice

`Render/GameRig.prefab` lights and frames the world in the family's colours (a key, fill and rim light with soft
shadows, the family's backdrop and post-processing). For the world itself, use `Core/Render`:
```csharp
var mesh = RoundedMesh.Box(new Vector3(1f, 1f, 1f), 0.15f);                    // also Cylinder, Capsule
renderer.sharedMaterial = WorldPalette.Material(index, RenderMaterials.SoftGloss); // the family's world colours
CameraShake.Shake(0.3f);  SquashStretch.Play(piece.transform);  HitFlash.Flash(renderer);
ParticlePresets.Burst(position, color);  FloatingText.Spawn(position, "+10", color);
```
Materials are assets in `Core/Presentation/Resources/Materials` (Lit, Matte, SoftGloss, Glow, Unlit,
ParticlesUnlit): never create one with `Shader.Find`, a build can strip the shader. Give every player action a visible,
audible or haptic answer (`IUiFeedback.Success()`, `Failure()`, `Impact(...)`).

## Reviews and updates

### Asking for a review

Call `RecordPositiveEvent()` on `ReviewPrompter` (constructor-injected) right after a moment the player enjoyed —
a level won, a goal reached — never at launch or in the middle of play. The third such moment asks the store for its
review dialog, then every tenth. Apple and Google allow only their own dialog and decide whether it shows; the game
never learns whether the player rated it. The sample's **Complete** button
(`Features/Sample/Presentation/SamplePresenter.cs`) shows where the call goes.

**Rate us** in Settings opens the store page: Google Play on Android; on iOS the App Store's write-a-review
page, which needs your numeric App Store ID (App Store Connect → App Information → Apple ID) in `appStoreId` in
`Assets/_Project/Core/About/AppConfig.asset`. Until it is set, the button is hidden on iOS.

### Forcing and offering updates

Host a JSON file over HTTPS and put its URL in `minVersionUrl` in `AppConfig.asset`:

```json
{ "minVersion": { "android": 12, "ios": "1.4.0" } }
```

`android` is the Bundle Version Code and `ios` the Version (Player Settings). An older build shows **Update
required** over the menu; it cannot be closed, and other scenes send the player back to it. A missing, unreachable
or broken file never forces an update. The game checks once a day when the menu first opens (on every launch while
an update is required), with a 5 second timeout, without delaying startup.

Without a forced update, iOS asks the App Store for the current version and shows **Update available** (Update /
Later) when a newer one is out; on Android, Google Play shows its own flexible update screen instead. On Android,
Update on the required panel starts Google Play's immediate update, or opens the Play Store page.

Google Play's review and update screens appear only for an app installed from Google Play: use an internal testing
track. A build installed with `adb` logs a warning and carries on. The iOS review dialog shows every time in a
debug build and never in TestFlight. The first Android build downloads the Play libraries from Google Maven, so it
needs a network connection. Unity adds the INTERNET permission because the game uses `UnityWebRequest`.

## Deep links

The URL scheme is Player Settings → iOS → Supported URL schemes, element 0 (`unitybase`); the Android build uses
the same scheme. Built-in paths: `unitybase://menu` and `unitybase://game`. Try them:

```bash
adb -s emulator-5554 shell am start -a android.intent.action.VIEW -d unitybase://game
xcrun simctl openurl booted unitybase://game
```

The iOS simulator asks "Open in …?" first; press Open.

A feature adds its own path, and gets the query parameters:

```csharp
// in a presenter's Start(); dispose the registration in Dispose()
registration = router.Register("shop", link => OpenShop(link.Query.TryGetValue("item", out var item) ? item : null));
```

`router` is the `DeepLinkRouter` from the root scope (constructor-injected).

## Build from the command line

```bash
Unity -batchmode -nographics -projectPath . -buildTarget Android \
  -executeMethod Kturker.UnityBase.Editor.Build.BuildScript.BuildAndroid -cmposeOut Builds/game.apk
Unity -batchmode -nographics -projectPath . -buildTarget iOS \
  -executeMethod Kturker.UnityBase.Editor.Build.BuildScript.BuildIOS -cmposeOut Builds/ios -cmposeSimulator
```

`Unity` here is the editor's binary, which is not on your `PATH` by default. `tools/unity.sh` runs the pinned editor for
you: `tools/unity.sh android . Builds/game.apk` and `tools/unity.sh ios . Builds/ios --simulator`. Set `UNITY_EDITOR_DIR`
if the editor is not in `/Applications/Unity/Hub/Editor/6000.3.25f1`.

Android: minimum API 25, IL2CPP, ARM64; add `-cmposeAab` for a Play Store bundle. iOS: minimum 15.0; open the
generated Xcode project in `Builds/ios`. `Assets/Plugins/iOS/PrivacyInfo.xcprivacy` is added to the app as its
privacy manifest.

## Signing for the stores

Android: copy `keystore.example.properties` to `keystore.properties` (it is git-ignored) and fill in `storeFile`,
`storePassword`, `keyAlias` and `keyPassword`. The command-line build signs with it and leaves your project
settings untouched; without it the build uses the debug key, which Google Play rejects. Create the keystore once
with `keytool` (instructions in the example file) and back it up: you cannot update the app without it.

iOS: open `Builds/ios/Unity-iPhone.xcodeproj` in Xcode, pick your team under Signing & Capabilities and archive.

## Tests

```bash
Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testResults Builds/editmode.xml
Unity -batchmode -projectPath . -runTests -testPlatform PlayMode -testResults Builds/playmode.xml
```
