# Live Showcase web UI (Marketplace, Gallery, Competition, My Store): reference inventory and rebuild spec

Research note, 2026-11-11 (code freeze: nothing in the repo was changed). Goal: rebuild the in-game Showcase pages so
they look and work page for page like live. Marks: **[P]** = proven by the archived files, the client or a dated
screenshot; **[I]** = inferred. Never paste decompiled client code here; the live page's own JavaScript is quoted only
by name (file / template / function).

Reference copies are private, outside the repo: **`<scratch>\webui-refs\`** (never commit or export them).

---

## 1. Headline findings

1. **The whole live SPA is recoverable [P].** archive.org holds the Showcase page shell (`www.landmarkthegame.com/showcase/`,
   2014-05-10 .. 2017-02-08), its complete JavaScript bundle (one `minify-js` URL, 147 source files: Backbone 1.x +
   Marionette + underscore + jQuery + Bootstrap 3, the store app, every template), its CSS bundle (7 source files, store.css
   1.4 MB) and most of its images and web fonts. The newest full set is **2017-01-06** (bundle `v=3210116094`,
   CSS `v=4248432788`); a 2015-02-04 bundle and 2014-08/2014-11 CSS show how it changed.
2. **The data is not recoverable [P].** The SPA read everything at run time from Daybreak's **Census** API
   (`/census/s:dgc/get/eqnl/<collection>?...`, proxied by www.landmarkthegame.com) and from POST-only REST calls
   (`/rest/*.json`). archive.org only has crawler GETs of the REST URLs, all `{"error":"SERVER_ERROR"}`, and no Census
   responses. The query format, collection names, field names and the game-side model (`convertDataToGame`) are fully in the
   JS, so a server can produce answers the original page accepts.
3. **The in-game window ran the same app as the website [P],** switched by a JS object the client injects,
   `window.SOEInGame` (`Mode`, `SteamId`, `EvalLUA`). But the client's browser only injects it for its whitelisted hosts
   [P]: `https://store(-main|-qa|-stage|-local).landmarkthegame.com/` and the same five on `eqnlandmark.com` (strings in
   `Browser\Resources\x64\BrowserCefChildProcess64.exe` at 0x83d48-0x83ec0; a `file://` string sits right before the list,
   meaning not traced yet [I]). So live's in-game MarketplaceUrl was `https://store.landmarkthegame.com/...` [I: host list +
   the rotator code rewriting `store.landmarkthegame.com` links as "internal"]. **store.landmarkthegame.com has no archive.org
   captures (re-checked 2026-11-11 with a wildcard CDX query: empty) [P];** the www copy is the same app [I: same bundle
   names, the `isInternal` / `link_in_game` handling].
4. **Our page is a different design [P]:** our own dark flexbox page (tabs Store / Gallery / Player Studio / Following /
   My vendors / Help, side list, 150 px cards, Lumen prices) instead of live's Showcase skin (navy-and-gold frame, image
   tab buttons, Search-by-Category tray, tag search with suggestions, landing grids + carousel, grid/list views with sort
   bar and filter column, framed detail modal, Likes ballot, Visit Claim popover, comments, Purchase Confirmation dialog).

---

## 2. Reference inventory (`<scratch>\webui-refs\`)

| Folder / file | What | Source URL (archive.org unless noted) | Date |
|---|---|---|---|
| `cdx/*.txt` | All CDX listings used: `showcase.txt` (37 captures of /showcase/*), `js.txt` (245 minify-js captures), `www.landmarkthegame.com_minify-css_.txt` (134), `rest_www.txt` (94 /rest/* captures), `img_all.txt` (700 /images/*), `img_store.txt` (186 /images/store/*), `fonts.txt` (25), `wikia.txt` (567 wiki images), `dcs_query.txt`, `ps_page.txt`, `assets_lm.txt`, `census_www.txt` | `web.archive.org/cdx/search/cdx?url=...` | fetched 2026-11-11 |
| `html/20170106_marketplace.html` | Page shell, `?_escaped_fragment_=/marketplace` (no server-side render: the crawler got the empty SPA shell) | `/web/20170106104425id_/https://www.landmarkthegame.com/showcase/?_escaped_fragment_=/marketplace` | 2017-01-06 |
| `html/20170106_gallery.html`, `20170106_competition.html`, `20140510_showcase_index.html`, `20150913_showcase_index.html`, `20160603_showcase_index.html`, `20140706_player-studio.html`, `20150610_player-studio-faq.html` | Same shell for the other routes, older shells, the Player Studio info page and FAQ (all arrived except the 2014-05-10 index; the PS FAQ is Daybreak's generic one: "DGC will share 40% of the net amount") | `/web/<ts>id_/<url>` | as named |
| `js/20170106_store_bundle.js` (675 KB) | Complete JS bundle | `/web/20170106104609id_/https://www.landmarkthegame.com/minify-js?locale=en_US&files=web-platform/component/global-nav^...^store/_modules/utils/census.module&v=3210116094` | 2017-01-06 |
| `js/split_20170106/` | The bundle split per source file (147 files, names = original paths with `/`→`__`) | from the above | |
| `js/templates_20170106/*.html` | Every underscore template unescaped to readable HTML (core 34, cart 25, my-store 28, header 7, search 3, pagination 1, marketplace 1, competition 1) | from the above | |
| `js/20150204_store_bundle.js`, `split_20150204/`, `templates_20150204/` | Older bundle (no Census, own REST search; My Store always on; marketplace landing page with grids) | `/web/20150204134146id_/...minify-js...` | 2015-02-04 |
| `css/20170106_store.css` (1.67 MB), `css/split_20170106/` | CSS bundle: browserErrors, global-brand-bar, footer-alerts, bootstrap, core, **store/store.css**, _pages/store.css | `/web/20170106104615id_/https://www.landmarkthegame.com/minify-css?...&v=4248432788` | 2017-01-06 |
| `css/store.readable.css` | store.css with the large inline `data:` blobs replaced by `url(DATA)` for reading | from the above | |
| `css/20141108_store.css`, `split_20141108/`, `css/20140814_store.css` | Older CSS (Nov / Aug 2014) | `/web/20141108020135id_/...`, `/web/20140814223751id_/...` | 2014 |
| `images/...`, `fonts/...` | Store images and web fonts at their original paths (`images/store/header/*`, `images/store/detail-view/*`, `images/store/search-view/*`, `images/store/cart/*`, `images/global/*`, `images/rotator/*`; fonts everquestnext, timesblank, timespartial, glyphicons) - counts in section 10 | `/web/<latest 200 capture>id_/https://www.landmarkthegame.com/<path>` | 2014-2017 |
| `api/*.json` | 35 archived REST responses: all `{"error":"SERVER_ERROR"}` (crawler GETs without a session) | `/web/2017010610xxxxid_/https://www.landmarkthegame.com/rest/<name>.json` | 2017-01-06 |
| `wiki-images/Landmark_Gallery_UI.png` (+ `Landmark_Showcase_Gallery_Tab_beta.png`, `Showcase_UI_Window.png`, `Trading-post.png` if fetched) | Fandom wiki screenshots of the **in-game** Showcase (Aug 2014) and Trading Post (Mar 2014). static.wikia.nocookie.net answers bots with a Cloudflare challenge (not bypassed); copies came from archive.org's 2025 captures | `/web/20250702130547id_/https://static.wikia.nocookie.net/landmark/images/1/1a/Landmark_Gallery_UI.png/revision/latest?cb=20140809221227` etc. | uploaded 2014-08-09 |
| `video/clip_8rXgt2zjYTE.webm`, `video/hi/tp_*.jpg`, `video/frames/` | "EverQuest Next Landmark - First Look: Marketplace" (Gamebrewtv, 2014-03-16), 0:40-6:00 at 360p: the **Trading Post** (the Showcase's 2014 name) in game: landing, detail modal, buy, list view, price-range filter | youtube.com/watch?v=8rXgt2zjYTE | 2014-03 |
| `video/clip_GF6-hRpYWhk.mkv`, `video/hi/ps_*.jpg` | "Kodi's Landmark Building Tips: Player Studio! ep 8" (2014-06-20): the **client's** Player Studio submit window (not the web page) | youtube.com/watch?v=GF6-hRpYWhk | 2014-06 |
| `video/subs_*.vtt`, `video/search*.txt` | Captions and the YouTube searches used (14 searches, ~250 results) | | |

Client side (already in the repo, read-only): `<0.695 install>\UI\Default\InGameMarketplaceBrowser.xml/.lua`,
`re/out/luabind_695.tsv` (Browser / Ui natives), `BrowserCefChildProcess64.exe` strings.

---

## 3. How the window and the page fit together

### 3.1 The in-game window [P]
- `InGameMarketplaceBrowser` (UI/Default/InGameMarketplaceBrowser.xml): window 1234×750, movable, title text
  **"Showcase"** (`#EFCA80`, style WindowTitle) on the EQN "SimpleWithTitleAndEndCaps" frame; two small buttons top right:
  **Refresh** (`RefreshPage()`) and **Close**; the page is drawn by `Marketplace.swf` into a **1200×675** area at (7,55)
  with a white backing. **So the live page was laid out for a 1200×675 viewport [P]** (the web CSS is fixed-width
  desktop Bootstrap; in game the `inGame` class and `window.SOEInGame` branches trim it).
- Lua (`InGameMarketplaceBrowser.lua`): ShowURL / NavigateToUrl / **ReloadAuthedUrl** (`Browser.ReLoadAuthedUrl`) /
  NavigateToNextPage / NavigateToPreviousPage / RefreshPage / OpenTagSearch; console command `/marketplaceclose` →
  `SoeGui.GetWindow('InGameMarketplaceBrowser'):Close()` (line 177).
- Browser natives (luabind_695.tsv): `OpenMarketplace` (MarketplaceUrl + `#!/marketplace`, mode "Marketplace"),
  `OpenGallery` (`#!/gallery`, mode "Gallery"), `OpenMarketplaceWithTags` (`/#!/marketplace/search/limit=50&filterEquals=Purchasable:1&SearchTags=<tags>`),
  **`OpenGalleryWithTags`** (FUN_1435e0db0; its URL string not traced yet - only the marketplace search string is in the
  exe next to `#!/gallery` and `#!/marketplace` [I: lead]), `SetMarketplaceMode` (load marketplace without reload),
  `ReLoadAuthedUrl`. The CEF child receives `SteamId`, `Mode`, `UpdateMode` messages (strings at 0x83c90-0x83cb8).
- Patch 2016-04-21 (forum 56960, Domino) [P]: "The shopping cart button in your upper left menu now opens the Marketplace
  (and your "My Store" details); The Gallery and Competitions areas are now accessed directly via your Travel menu". This
  is the `SOEInGame.Mode` split in the 2017 app (3.3).

### 3.2 What the page calls in the client: `SOEInGame.EvalLUA(lua)` [P] (2017 bundle; the same set in 2015)

| Page action (file) | Lua sent | Client side |
|---|---|---|
| Any `<a target="_blank">` click in game (app.js) | `SoeGui.BrowseTo( "<href>" )` | opens the URL in the system browser [I] (FUN_14311cb10 dispatches BrowseTo / OpenMarketplaceTo) |
| Back / forward arrows (app.js, history view) | `SoeGui.GetWindow( "InGameMarketplaceBrowser" ):NavigateToPreviousPage()` / `:NavigateToNextPage()` | window Lua |
| Keep-alive or session failure, commerce errors (app.js, account / gamecommerce models, cart) | `Ui.DoCommand( "/marketplaceclose" )` | closes the window |
| Page loaded without `SOEInGame.Mode` (app.js) | `Ui.DoCommand( "/marketplaceclose" )` | closes |
| Category picked (header/category.view) | `Ui.MarketplaceCategorySelected( <categoryId> )` | WallOfDataMarketplacePacket 0xCE sub 8 "MarketplaceCategorySelected" (telemetry, FUN_1435cf090) |
| Detail modal opened (core/modal.view) | `Ui.MarketplaceItemDetailPanelActivated( <BundleId> )` | 0xCE sub 8 "MarketplaceDetailPanelForItem" (FUN_1435cf660) |
| Purchase succeeded (cart.module) | `Ui.MarketplaceItemPurchasedFromDetailPanel(<BundleId>)` or `Ui.MarketplaceItemPurchasedFromBuyNowButton(<BundleId>)` (name built from `purchasedFrom`) | 0xCE sub 8 "MarketplacePurchFromDetailPanel" / "...BuyNow" (FUN_1435cf980 / FUN_1435cfd90) |
| **VISIT CLAIM → Continue** (core/modal.view `teleportToLocation`) | `Ui.AbilityStart( 197, 0, '<ClaimGUID>' )` then `SoeGui.GetWindow( 'InGameMarketplaceBrowser' ).visible=false` | ability 197 = travel to the build site [I: ability id from the page; check the ability table] |

The client calls into the page (Landmark64 runs JS in the store frame) [P]: `document.FinalizeThirdPartyOrderTransaction(%d,"%s")`
(Steam order result, FUN_143b568b0), `document.RefreshStationCashBalance()` (FUN_143b5d280), `document.RefreshWebSession()`
(app.js defines all three: Steam response event, `cart:balance`, `session:ping`).

**The purchase itself went over the web [P]:** cart → `/rest/preview-order.json` → `/rest/place-order.json`
(PlaceOrderResponse.Success == "1") against Daybreak's commerce service (wallet = Daybreak Cash, `/rest/commerce/11/*.action`
for wallet / cards / Steam). The page does **not** call the InGamePurchaseStoreScreen natives (no `PurchaseBundleWithInGameCurrency`
or other store natives anywhere in either bundle) [P], so those natives' caller (OPEN-LEADS L169) is still not found -
they were not this page.

### 3.3 Modes (app.js `initialize:before`) [P]
- In game, `SOEInGame.Mode == "Marketplace"` → only the **Marketplace** module loads; any other mode (the client sends
  "Gallery") → **Gallery** and **Competition** load. `Store.config.core.module` = mode lower-cased; the default route
  `#!/` goes to it.
- Out of game (website) → Marketplace, Gallery, Competition load. **My Store is `load:false` in every branch in the
  2017 bundle** (its tab no longer shows; the module code is still there) [P]. In the 2015 bundle all four always loaded,
  My Store with `authenticate:true` [P].
- In game the page also hides the bottom pagination, starts a 10-minute keep-alive (`/rest/keep-alive.json`, closes the
  window on failure), routes `_blank` links to `SoeGui.BrowseTo`, and lets in-game users comment without the web
  "permissions" check [P].

---

## 4. Page shell and header (2017) [P]

Shell (`html/20170106_marketplace.html`): Daybreak brand bar + gold bar + Landmark nav (About / FAQ / Showcase) + footer -
**website chrome only** [I: in game the store host served a page without it; not archived]. The app part:

```
#store-page.content-wrap
  .storeHeader
    #upperBar   [#historyCont: back/forward arrows] [#modeCont: ul.mode-nav of image buttons] [#userCont: Balance]
    #lowerBar   [#category: "SEARCH BY CATEGORY" tray] [#search: tag search + button] [#follows] [#performance]
#contentContainer            (landing or search results)
#modalContainer.modal        (9-slice framed modal: corners/sides divs + #modalContent)
```

- **Mode buttons** (`Header.tpl['mode-button']`): `<a data-role="<id>" class="mode btn-<id>[ active]">` with background
  images `images/store/header/btn-marketplace.png`, `btn-gallery.png`, `btn-competition.png`, `btn-my-store.png`
  (sprites with icon + caps text; the 2014 wiki screenshot shows "MARKETPLACE / GALLERY / COMPETITION / MY STORE" tabs
  with cart / picture / trophy / cart icons, the active tab lighter).
- **History** arrows: `a.history.btn-arrow-left/right`.
- **Balance** (`nav-user`): "Balance: <n>" in a rounded pill (`border-radius:14px`, gradient `#243a50`→`#132432`) with the
  DBC coin (`images/store/dbc-icon*.png`).
- **Category tray** (`category-container`): link "SEARCH BY CATEGORY" (`category-button.png` + arrow), opens `#categoryTray`
  with `ul.cat-list` of main categories and `ul.sub-cat-list` children. Marketplace categories come from metadata type
  `Categories` (each category = one filterEquals value from `Names[].PropertyValue`); Gallery from `GalleryCategories`
  (children = tags; picking one searches `SearchTags`). Competition: empty list.
- **Search** (`Search.tpl['searchBar']`): input `#searchBar`, placeholder **"Enter <Marketplace|Gallery|Competition> Search Tags"**,
  overlay `#suggestBarRender` that colours words, button `.suggest-btn` (search-field-bg-btn.png, 124×39), suggestion list
  `ul#suggestionList` (tags from metadata type `Tags`, offered from 3 typed letters, arrow keys + Enter, Space commits a
  word). The 2014 screenshot shows the suggestions in green in a dark drop list and the button text "FIND IT!".
- Fonts: body **"Open Sans" 300/400/600** (Google Fonts); search field **"TimesBlank"** / "TimesPartial" (web fonts in
  `fonts/`); headings Droid Serif / "everquestnextregular" in older CSS. Main colours in store.css: navy `#283749`,
  `#162331`, `#15212f`, `#394551`; gold `#d5b681`, `#b99f73`; greys `#97a4ae`, `#818181`; white text. Header backgrounds
  `images/store/header/upper-bar-bg.jpg`, `lower-bar-bg.jpg` (46 px high).

---

## 5. Pages

### 5.1 Marketplace (`#!/marketplace`)
- **2017 [P]:** the landing is a **search grid**, not the 2014 landing: `displayLanding` runs a Census "recommended"
  search type 2 with `filterEquals=Purchasable:1,PlayerStudioName:SOE`, limit 50, grid view. Default search for the mode:
  `filterEquals=Purchasable:1,PlayerStudioName:SOE`. Filters column from metadata `ExchangeFilters`.
  - The `landing` config is still defined (unused in 2017): top-left "Daybreak Games Store" (6, SOE items), centre
    carousel, top-right "Currently Trending" (6, `PlayerStudio:1,Purchasable:1`, recommendation type 3), bottom
    "Recommended based on:" tabs **What's Hot** (type 8) / **Your Searches** (5) / **Your Friends' Searches** (7), 10 each.
- **2014-2015 [P]:** that landing was shown (video 8rXgt2zjYTE frames tp_48: "What's New" left, carousel "What's coming up in
  Landmark!" centre with three labels, "Currently Trending" right, "Recommended based on:" with "Your Purchases / Your
  Searches / Your Friends' Searches"; 2015 bundle titles "SOE Store", "Currently Trending", "What's Hot"...).
- Purchasable card (`purchasable-bundle`): image (sale snipe `sale-tag.png` when on sale; `psIcon` badge for Player
  Studio items), hover **"BUY NOW!"** strip (clicking it buys straight away, `purchasedFrom=BuyNowButton`), name,
  price + coin (`em.sc-icon`; on sale: struck `orig-price` + `sale-price`), creator ("DGC" for Daybreak items).
- List row (`purchasable-list-row`): icon / name + tags joined by "/" / likes / creator / date (MM/DD/YYYY) / price /
  **BUY NOW!** button (+ "SALE").
- Sort bar (list view): **Name, Likes, Creator, Creation Date, Price** (click toggles asc/desc; Likes starts desc). Grid
  view shows "SORT BY:" + the current sort (marketplace: "Random"). View switch: grid / list icons.

### 5.2 Gallery (`#!/gallery`)
- Landing (2017) [P] (`Gallery.config.landing`): **top-left "Leaderboard"** (6 most liked, `PrimaryItemType:3`,
  `sort Likes:-1`; the header shows "2nd Place / 1st Place / 3rd Place" over the first three), **centre carousel**
  (DCS rotator, below), **top-right "Rising Stars"** (6 most liked of those listed in the last 14 days, `Recent:]<ms>`),
  **bottom "What Are You Looking For?"** tabs: **Combat** (default), Story, Puzzle, Trade, Tutorial, Holiday, Fantasy,
  SciFi, Modern, Scary (each 10, `SearchTags=<tab>`, random seed). Each box has "More ▸" (`a.view-link`) → full search.
  This matches the dev post of 2016-04-21 ("leaderboards (most-liked build sites) and "rising stars" (recently listed
  build sites)").
- Default search: `filterEquals=PrimaryItemType:3`, `sort=Votes:-1`; filters from `GalleryFilters` ("Inactive" is a
  not-range filter); categories `GalleryCategories`.
- Card (`non-purchasable-bundle`): image, name, **"<n> likes"**, creator; for PvP games a players badge
  (`GameState` 3 = queuing → current/min, 6 = active → current/max). List row adds a "Claim Type" cell (PvP queuing /
  active icons or "build-out").
- 2014 wiki screenshot: Gallery landing then was "Fantasy" / carousel / "Sci-Fi" with "View More ▸", bottom tabs
  "Recent Entries / Modern / Historical". 2015 bundle: "Games" / carousel / "New Build-Outs", bottom "Other Categories"
  Fantasy / SciFi / Modern.

### 5.3 Competition (`#!/competition`)
- Landing = search grid [P]. Default search `filterEquals=Purchasable:0`, `filterRange=PrimaryItemType:2:3,ContestId:0:999`,
  `sort=PlayerStudioName:0:0`. Filters from metadata `CompetitionFilters`: a filter whose Property is **Voting** lists
  contests still open for votes, merged into the **Active** filter; the others (past contests) become filters; each
  contest gets `votable` 1/0. Contest list `CurrentContests` (Enabled "0" + name in `showWinnersOnly` =
  ['Landmarks of Landmark'] → shown as winners only). Archived example searches: `filterEquals=ContestName:Qeynos Foundation,Purchasable:0`,
  `SearchTags=contest_halloween`, `gallery/search/s/contest_landmarks_of_landmark`.
- Detail: "VOTE ON THIS CLAIM" + **Votes** (instead of "RATE THIS ITEM" / Likes). Sort: Name, Votes, Creator, Creation Date.

### 5.3b In-game screenshots (wiki, uploaded 2014-08-09) [P]
- `wiki-images/Landmark_Gallery_UI.png` (800×500, Gallery landing in game): window title plate "SHOWCASE" above the
  frame, close (x) top right; row 1: back / forward arrows, tabs **MARKETPLACE** (cart+coin icon), **GALLERY** (active,
  lighter blue), **COMPETITION** (trophy), **MY STORE** (cart), right "⊕ Balance: 0" + gold coin; row 2: "Search by
  Category ▼" button, search field with typed "Craf" and a drop list of green suggestions (crafting / Aircraft / Craft),
  **FIND IT!** button with magnifier; content: left box "Fantasy" and right box "Sci-Fi" (title bar + "View More ▸",
  3×2 thumbnails with names), centre carousel (banner "Looking for Help & Tutorials", three labels "What Lies Ahead? /
  Read The Beta FAQ! / Check Out The Latest Updates!", arrows), bottom white panel "Recommended based on:" with tabs
  "Recent Entries / Modern / Historical" and 10 thumbnails. Colours: dark navy frame, gold serif titles, blue tabs.
- `wiki-images/Landmark_Showcase_Gallery_Tab_beta.png` (800×467, Gallery search in game): left column "Filter by:"
  with drop-downs **Worlds** ("Select Worlds") and **Islands** ("Select Islands"), "✕ Clear Filters" at the bottom;
  bar "SORT BY: Random" + grid / list icons; "Show: 50 |100 |150" and "◀ Page [1] of 3 ▶"; heading "**1 matched tag** -
  50 items"; results on a light patterned background, 7 columns of square thumbnails with the site name under each.
- The 2014 video (`video/hi/tp_*.jpg`, title "TRADING POST"): same frame; detail modal "Created by SOE", big render,
  price "900" + coin, green **BUY NOW!**, round blue vote button with count; list view columns Name / Rating / Total
  Ratings / Creator / Availability / Creation Date / Price with a green BUY NOW on hover; left filter "Select Range"
  (price) and a "SUBMIT" button.
- The June 2016 page shell (`html/20160603_showcase_index.html`, launch week) has the same app layout (historyCont /
  modeCont / userCont / follows / performance) but its bundle (`v=4236974994`) and CSS (`v=2574970997`) were not archived;
  the 2015-09 bundle (`v=536128191`) neither. The nearest bundles are 2015-02-04 and 2017-01-06 [P].

### 5.4 Search results (all modes)
- Route `#!/<section>/search/<params>` (search.module `loadSearch`), params as a query string: `limit` (50/100/150),
  `start`, `filterEquals=K:V,K:V`, `filterNotEquals`, `filterRange=K:min:max`, `filterNotRange`, `sort[]=K:dir[:numeric]`
  (`sort=` also accepted), `SearchTags=word+word`, `view=grid|list`, `randomSeed`, `cache`, `cAuth`. Keys are the
  game-side names (`Purchasable`, `PlayerStudio`, `PlayerStudioName`, `PrimaryItemType`, `ContestId`, `ContestName`,
  `Votes`/`Likes`, `LaunchTime`, `Recent`, `Price`, `WebData.Names[0].Text`...) mapped to Census keys (section 6).
  Older forms seen in captures (`search/q/<text>`, `search/r/default/Votes:1`, `search/s/<tag>`) now 302 [P].
- Layout (`search-results-layout`): left `.filters` column (194 px): "Filter by:" + **Clear Filters**, collapsible groups
  (`tagResultsFilterCompositeView`: title toggles, links with a mock checkbox, "Show more..." after 7), in game in a
  scroll box `#filterScrollContainer.inGame`; right: sort bar `#sortingDiv`, results grid / list, pagination
  (`paginationView`: "Category: <name>", "Show: 50 | 100 | 150", prev / "Page [n] of N" / next).
- Empty: "No Items were found using these search parameters." / "NO MATCHING RESULTS". Loading: "Loading..." +
  `images/store/loadanim.gif`. Missing image → `default-claim.jpg` (large) / `default-claim-sm.jpg`.

### 5.5 Detail modal (all modes; `bundle-modal-content` + body templates)
- Framed modal (`modal-border-caps.png`, `modal-side-borders.jpg`), header: type icon + mode name in caps
  (`modal-type-icon-sprite.png`), **"Created by <name>"** ("Daybreak Games" for SOE) with a **FOLLOW** button (disabled
  until logged in), close button. Left / right **previous / next item** tabs with thumbnail + name. Footer: Player Studio
  badge, tags joined by "/", **"Find more like this"** (searches the tags); clicking the creator searches their items.
- **Purchasable body:** left ballot (**vote** button, "Likes <n>"); centre image viewer (big image, zoom button, side
  paddles, thumbnail strip 128 px per image, dot pagination 26 px per image, hover previews); right: name, price + coin,
  **BUY NOW!** (bundles: "BUY BUNDLE NOW!"). Tabs **Item Info / Comments** (+ expand). Player Studio design info text:
  "**Attention:** You are purchasing the Design, NOT the recipes or materials needed to use it. You will still need to
  acquire the resources and prop recipes before you can place it on your Build Site." then **Required Resources**:
  Materials / Props / Area, Description. Daybreak items: Creation Date, Number of Claims Required (>1), Block Count (>9),
  Materials Used, Props Used, Block Dimensions, Description. Bundles (`PrimaryItemType` 4): "This Bundle contains:" icons,
  per-item panels and a sub-item tab strip.
- **Gallery / competition body:** images left (PvP header with game name and players), right: name, "RATE THIS ITEM" /
  "VOTE ON THIS CLAIM", ballot, "Likes <n>" / "Votes <n>", **VISIT CLAIM** button (only in game and when the bundle has a
  ClaimGUID), description. Bottom: Comments tab for build sites; otherwise Creation Date, World, Island, "Location of
  claim: x, y, z", claims required, Block Count, Materials, Props, Block Dimensions, Description.
- **Visit Claim popover** (`visitClaimPopoverContent`): header "Visit Claim", icon, "Are you sure you would like to teleport
  to this claim?", **Cancel** / **Continue** → `Ui.AbilityStart(197,0,ClaimGUID)` + hide window.
- **Comments:** textarea "Leave your comment", "Allowed Characters: A-Z, a-z, 0-9 and special characters ! # * & $ % @ : ;
  ( ) { } [ ] / _ , . ? ' " ^ + = -", Cancel / **POST**; "Sort by Most Popular / Newest / Oldest"; each comment: author •
  time, likes + **LIKE**, • **Report**. Out of game without login: "Login required in order to post a comment. LOGIN".
- **Voting:** `/rest/rate-product-bundle.json` (RateProductBundleResponse.Success "1" → Votes+1, HaveVoted). It is a web
  call, not the client's AddVote packet [P]; our server's like rules (one per player, not own, listed only) apply [I].

### 5.6 Purchase flow (cart.module / cart.view / cart.templates) [P]
- Buy → wallet check → **"Purchase Confirmation"**: "You are about to purchase <span>1 <Name></span> from the marketplace."
  buttons **"No thanks"** / **"Yes, continue to purchase"** (quantity chooser 1-50 in `double-region` for stackables).
- Success: **"Congratulations"** - "Your purchase is completed.<br />Be sure to check out more items available in the
  marketplace." Errors: "Oops!", "Cannot Purchase", "Login Required" ("You must be logged in to complete this action..."),
  "Session Expired" ("Your session has expired due to inactivity."), "Your session is about to expire" (countdown, "Stay
  Logged-In"), "Founders Pack Required" / "You do not have access to Landmark.", top-up / card / zip-code screens (real
  money; not wanted here). Server down: "The store is not available now" - "We're sorry, the Landmark Showcase is not
  available at this time. Please check back later. Thank you." (`is-game-commerce-service-online.json`).

### 5.7 My Store (`#!/my-store`; hidden in the 2017 bundle, live in 2014-2016) [P]
- Grid / list of the creator's own products (`auth_users_store_bundle`, limit 150, `filterEquals=ContestId:-1`); list
  columns Name, Status, Creation Date, Price; **EDIT** button (only for status -2 / -1 / 2).
- Status map: -2 sub-product-non-active, -1 deleted, 0 unknown, 1 **review**, 2 **approved**, 3 cs-review, 4 **rejected**
  (badge images `#bundleState.<name>`).
- Admin modal steps: **Status** (Active "Item is currently listed in the Marketplace for sale." / Inactive "Item is not
  currently listed in the Marketplace but may be reactivated at any time."), Bundle Items, Images, **Price** ("Edit the
  item price below. [Minimum Price: n] An additional listing fee may be necessary..."; confirm texts with / without fee /
  top-up), **Title and Description** ("PLEASE NOTE: By editing the title and/or description this item will be temporarily
  removed from the Marketplace while under review."), **Tags** ("Edit Item Tags", ADD, 10/10), Submit ("You have successfully
  submitted <name>. You will get an email and a confirmation message in-game after the review is complete.").
- **FOLLOWS** button → modal "FOLLOWS": tabs Following / My Followers; "Follow a Creator" (suggest bar "Enter creator name",
  ADD) and "Follow a Tag" ("Enter tag(s)", ADD); "Currently Following" with "Filter: All | Creators | Tags"; My Followers
  list with "Follow +". REST `follow-creator.json` {creator, remove} → FollowAccountResponse.Success, `follow-tag.json`;
  list from `get-account-store.json`. Empty My Store: "NEW! You can now follow Creators and Tags! START FOLLOWING".
- **PERFORMANCE** button → Highcharts sales chart per item (Census `auth_users_bundle_purchases`, `category_purchases`),
  "All Categories / My Items", "HISTORICAL DATA". Empty: "NO ITEMS FOUND - Create In-Game Items for the Landmark Showcase!
  LEARN MORE".

---

## 6. The data API the SPA used [P: request shapes from the JS; responses not archived]

### 6.1 Census (read)
`GET /census/s:dgc/get/eqnl/<collection>?<query>` (relative to the page host; `Census.config.baseUrl="/census"`).
Query commands (Census syntax, `census:parse`): `field=value` / `field=<op>value` (eq, ne, gte, lte), `c:join=...`,
`c:sort=field:dir`, `c:limit`, `c:start`, `c:show/hide`, `c:count=1`, `c:randomize=<seed>`, `c:cache=long|medium`,
`c:authenticate=false`; tag search as a sub-query on `bundle_tag_search` (`search_tags`, returns `MatchCount` for
relevance); recommendations as a sub-query on `bundle_recommendations` (`type` 2/3/5/7/8).

| Collection | Used for | Joins |
|---|---|---|
| `store_bundle` / `store_bundle_detail` | Marketplace list / detail | detail: bundle_material, bundle_contributor, bundle_image, bundle_prop, sub_bundle |
| `gallery_bundle` | Gallery list and detail | same |
| `competition_bundle` / `competition_bundle_detail` | Competition | same |
| `auth_users_store_bundle` | My Store | same |
| `bundle_comment` | comments (`bundle_id`, limit 1000) | - |
| `category_purchases`, `auth_users_bundle_purchases` | My Store performance | - |

Response: `{ "<collection>_list": [ {...} ], "returned": n, "count": total }`. Bundle fields read
(`EQNL.Bundle.convertDataToGame`): `bundle_id, product_id, name, description, creator_name, player_studio, rating,
total_votes, item_type, purchasable ("true"), price, min_price, created (unix s), created_date, contest_id, contest_name,
contest_winner, publish_status, world, continent, loc_x/loc_y/loc_z, voxel_size_x/y/z, claimguid, search_tags
(space-separated), game_state`, joined lists `image[] {image_index, primary, image_type (0 large, 1 thumb for SOE items, 2 small), url}`,
`material[] {display_name}`, `prop[] {display_name, image_set_id, key}`, `sub_bundle[] {sub_bundle_id, primary}`,
`contributor[]`. Comment fields: `product_id, bundle_id, comment_id, likes, reports, author_name, comment_text, created_time`.
`item_type` (PrimaryItemType): **1** Daybreak item, **2** design (template), **3** build site (claim), **4** bundle [I from
filters and templates]. Images: `https://assets-cdn.daybreakgames.com/uploads/lm/images/<kind>/(large|small)/<24-digit id in
3-digit folders>.jpg` (a 2015 capture of `.../images/claims/large/000/002/731/260/560/706/140/092.jpg` exists, 404) [P];
our server already serves this shape under `/uploads/lm/images/templates[N]/...` (docs/showcase.md).

### 6.2 REST (POST, form-encoded, JSON replies; host = page host)
`metadata.json` (type = Categories | ExchangeFilters | GalleryCategories | GalleryFilters | CompetitionFilters |
CurrentContests | MyStoreFilters | Tags; reply `{ "<type>": [...] }`, categories `{EntryData:{CategoryId, WebData:{Names[], ChildNames[]}}}`,
filters `{Filters:{Property, DisplayNames[], Choices[{Locale, Values[{Text, PropertyValue}]}], filterType, filterStyle}}`),
`search.json`, `recommendations.json`, `get-bundle.json`, `get-viewer-dependent-bundle.json` (HaveVoted etc.),
`bundle-position.json`, `get-account-store.json`, `get-comment.json`, `add-comment.json`, `like-comment.json`,
`report-comment.json`, `rate-product-bundle.json`, `follow-creator.json`, `follow-tag.json`, `update-status.json`,
`update-name.json`, `update-desc.json`, `update-name-and-desc.json`, `update-tags.json`, `preview-listing-fee.json`,
`deduct-listing-fee.json`, `add-bundle.json`, `add-bundle-item.json`, `remove-bundle-item.json`, `make-bundle-primary.json`,
`instanced-game-data.json`, `preview-order.json`, `place-order.json`, `get-token.json`, `get-commerce-sessionid.json`,
`keep-alive.json`, `is-user-logged-in.json`, `does-user-have-permissions.json`, `is-game-commerce-service-online.json`,
plus `/rest/commerce/11/*.action` (wallet, cards, Steam: not wanted). Reply envelopes seen in the JS: `PlaceOrderResponse.Success`,
`RateProductBundleResponse.Success`, `FollowAccountResponse.Success`, `{"success":"true"}` (keep-alive),
`{"does-user-have-permission":"true"}`, `{"game-commerce-service-online":"false"}`, `{"error": "..."}`.

### 6.3 Carousel
JSONP `https://assets.daybreakgames.com/query?type=store_rotator_list&subtypeAllOf=store,eqnl,<mode>Tab` →
`rotator_*` objects `{image, link, link_in_game, nav_text}`; links on `store.landmarkthegame.com` are internal. **No
archived store rotator responses** (CDX of assets.daybreakgames.com/query has only PlanetSide 2 news) [P].

---

## 7. Wiki / forum rules and wording (already in design/; summary)
- Wiki Showcase: B or the cart icon opens it; tabs Marketplace (Daybreak Cash refills, build site slots, player designs),
  Gallery (publish build sites), Competition (past / ongoing contests; winners shown near the Spire / Chaos Caverns),
  My Store (manage Player Studio items; follow creators and tags).
- Wiki Gallery: publish = name + up to 4 screenshots + tags (tags are the only required step); custom message shows in the
  listing; search by tags; drop-downs filter results; screenshots may take an hour to update.
- Forum 33822 (2014-04-25): one word per tag, up to 10 tags, highlighted known tags while typing.
- Wiki Player Studio: min price 25 SC (2014); $1 listing fee; peer review by players who spent 1000 DBC, rejects go to staff;
  creator anonymous in review. Kodi video (2014-06): "25 is the minimum price right now but depending on your voxel count
  that price will go up" [P caption].
- Forum 56960 (2016-04-21): Showcase update - cart → Marketplace + My Store; Gallery / Competitions via Travel menu;
  Leaderboard + Rising Stars; slow loads; in-game browser problems on older systems.

---

## 8. Differences: live vs ours (Resources/Web + WebPages.cs)

| Area | Live [P unless marked] | Ours now | Change |
|---|---|---|---|
| Framework | Backbone/Marionette SPA, Bootstrap 3, jQuery; `#!/` routes | one ES5 file, `location.hash` switch | keep ES5 (Chrome 33) but mirror live's route grammar and DOM ids/classes |
| Modes / tabs | image tab buttons Marketplace / Gallery / Competition (/ My Store until 2016); in game **Marketplace mode shows Marketplace only, Gallery mode shows Gallery + Competition** | text tabs Store / Gallery / Player Studio / Following / My vendors / Help, all always | split by mode (we cannot get `SOEInGame.Mode`; read it from the URL the client opens: `#!/marketplace` vs `#!/gallery`) |
| Header | back/forward arrows, Balance pill with coin, Search by Category tray, tag search with suggestions + button | plain search box + "who" text | build header as live |
| Marketplace content | Daybreak items + Player Studio designs in one list (`PlayerStudio` badge, creator), sort Name/Likes/Creator/Date/Price, grid/list, filter column, pagination 50/100/150 | side list of sections/groups + cards; Player Studio on its own tab | merge Player Studio into Marketplace; add list view, sort, filters, pagination |
| Gallery landing | Leaderboard (top 3 marked) / carousel / Rising Stars / "What Are You Looking For?" 10 tag tabs | one sorted list | build landing |
| Competition | own tab, Active / Voting / past contest filters, Votes, winners-only for Landmarks of Landmark | contest names inside gallery rows | add Competition page |
| Detail | framed modal with prev/next, image viewer, ballot, Item Info / Comments tabs, Find more like this, Follow, Visit Claim popover | our detail panel | rebuild as live modal |
| Voting | page button (REST) | in-game like only (AddVote) | add a vote endpoint using the same Ratings rules |
| Comments | per bundle, sort, like, report, allowed-characters text | gallery comments exist (`/api/gallery/comments`) | extend to designs; add like / report / sort |
| Buying | confirmation dialog wording, Congratulations | toast | use live dialog texts (prices stay Lumens on this server: decided) |
| Visit | `Ui.AbilityStart(197,0,ClaimGUID)` via EvalLUA | `/api/visit` server-side travel | keep server-side (EvalLUA blocked for our host); same popover text |
| My Store | statuses review/approved/rejected/cs-review, edit status / price / title / tags, follows modal, performance chart | Following tab only; listing done in client | add My Store page (status list + follows); edits optional |
| Following | Follows modal, Follow a Creator / Follow a Tag, Filter All / Creators / Tags, My Followers | Following tab | restyle into the modal; add My Followers |
| Client callbacks | EvalLUA telemetry, close, back/forward, BrowseTo | none | not possible on our host (whitelist); window's own Refresh/Close work |
| Sign-in | client `ReLoadAuthedUrl` + web session cookies | token via ClientLua.RunCode ShowURL | keep ours |
| Fonts / colours | Open Sans, TimesBlank, navy `#162331`/`#283749` + gold `#d5b681`; image sprites | Segoe UI, `#101820` + `#e8c46a` | adopt live palette; the live images/fonts are Daybreak's (see 9) |
| Viewport | 1200×675 in game | fluid | design for 1200×675 |
| Extra (ours) | - | My vendors, Help, free-store notes | keep, styled as extra modes |

---

## 9. Suggested build order (later build step; nothing done now)
1. Header + shell at 1200×675: mode tabs (by URL), history arrows, Balance (Lumens), category tray, tag search with
   suggestions, live colours/fonts (own lookalike art first; using Daybreak's archived images/fonts in a public release is a
   rights question to settle first [I]).
2. Search results engine: live route grammar (`#!/<mode>/search/limit=..&filterEquals=..&SearchTags=..&sort[]=..&view=..`),
   grid/list templates, sort bar, filter column, pagination. Make `OpenMarketplaceWithTags` URLs land correctly.
3. Detail modal (purchasable + non-purchasable bodies, image viewer, prev/next, Find more like this, Follow).
4. Purchase dialogs (Purchase Confirmation / Congratulations / errors) over our `/api/take` and `/api/studio/take`.
5. Gallery landing (Leaderboard / Rising Stars / tag tabs; carousel with our own slides) + Visit Claim popover.
6. Competition page (contests from Contests.cs: Active / Voting / past; Votes).
7. Comments (designs + sites, like / report / sort) and the page vote button.
8. My Store (own products with statuses; Follows modal with My Followers; optional edits and performance chart).
9. Optional: a JSON layer shaped like live's Census / REST so the archived page itself could run against us (only useful
   if the `SOEInGame` host problem is solved; see OPEN-LEADS).

---

## 10. Fetch log, gaps and open leads
- archive.org was "Temporarily Offline" / refused connections several times on 2026-11-11 (504s, curl exit 7); fetching
  was paused and resumed with 3 s spacing and 90 s back-off (`cdx/dl-log3.txt`).
- **Final counts:** 198 images (146 under `images/store/`, incl. all of `images/store/header/`: btn-marketplace /
  btn-gallery / btn-competition / btn-my-store = 3-state sprites normal / hover / active, upper-bar-bg, lower-bar-bg,
  search-field-bg-btn, category-dropdown-bg, dbc-icon, sc-icon, topup-plus, my-store-btn), 8 font files, 7 HTML pages,
  2 JS bundles (+147 / 132 split files, 2 template sets), 3 CSS bundles, 35 REST stubs, 2 wiki screenshots, 2 video clips
  (+85 frames). Still missing: `html/20140510_showcase_index.html`, `images/global/flags/en.png` (archive refusals),
  18 referenced images never archived (`cdx/images-missing.txt`, e.g. `images/store/dbc-icon.png` at the old path,
  `images/store/sc-icon.png`; the header copies exist), wiki `Showcase_UI_Window.png` / `Trading-post.png` (not in
  archive.org; static.wikia blocks bots).
- Not found yet (keep in OPEN-LEADS L137): any capture of store.landmarkthegame.com / store.eqnlandmark.com (the in-game
  host), Census or REST responses with data, the store rotator list, a 2015-2016 video of the in-game Showcase (searched
  14 YouTube queries; only the 2014 Trading Post video and the client Player Studio window found), live's metadata lists
  (category / filter names: the 2014 video shows a price "Select Range" filter; the 2014 wiki shot shows tags crafting /
  aircraft / craft as suggestions).
- New leads: (a) does the CEF child accept `file://` pages for `SOEInGame` (string before the host list)? (b) the URL
  `Browser.OpenGalleryWithTags` builds (FUN_1435e0db0); (c) ability 197 = travel to claim? (d) whether the client's
  `ReLoadAuthedUrl` adds a ticket our page could use; (e) whether metadata lists (Categories / Tags) exist in client data.

## Bridge host check (2026-11-11, from the named decompile)

The in-game browser adds `window.SOEInGame` only when the page URL starts with `file://` (FUN_143b5e340) or with one of
10 store addresses hard-coded in the exe (FUN_143b5e420):
- `https://store.landmarkthegame.com/`
- `https://store-main.landmarkthegame.com/`, `https://store-qa.landmarkthegame.com/`,
  `https://store-stage.landmarkthegame.com/`, `https://store-local.landmarkthegame.com/`
- the same five on `eqnlandmark.com`

Both callers (the V8 context setup at part_0139 ~20703, and the navigation check at ~30485) test `file://` first, then
the store list. The list is code, not ClientConfig.ini. So `MarketplaceUrl` pointing at our server never gets the
bridge, but a **`file://` page does** [P].

The way in without touching game files: LaunchPad installs the Showcase page as local files (e.g. under %APPDATA% or
the LaunchPad folder) and writes `MarketplaceUrl=file:///…/index.html` in ClientConfig.ini (it already writes that
key). The page then loads its data from our web server by XHR, with the server answering CORS for origin `null`
(Chrome 33 sends that for file pages) [I: XHR from file:// to be checked in the client's CEF build]. With that,
Visit Claim, the close button and the balance refresh can work as on live.

## Decision (user, 2026-11-11): the server relay

The Showcase keeps being served from our web server. The bridge's jobs go page → our server → client:
- **Visit Claim:** the server moves the player, or starts ability 197 through ClientLua.
- **Close window:** a client UI function run by ClientLua (Command 0x1E/0x53, function name + 3 floats); the
  function name is still to find in the UI scripts.
- **Balance:** the server sends the wallet update packet.
- **Purchase completion:** server-side delivery.

The `file://` page stays an option only for a bridge-only feature players would miss. To find before the build: the
client Lua functions for hide-Showcase, claim visit and balance refresh (re/as3_695, client Lua, leads.py grep).
