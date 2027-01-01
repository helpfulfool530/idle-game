# Cedar Hollow Fishing

A first-person fishing simulator for the PC, with the realism of Russian Fishing 4 as its measure. The first water is
Cedar Hollow Lake, a made-up lake in the Cascade foothills, fished with a float, with lures, and on the bottom.
Two hours up a trail lies the second, Marten Tarn: small, cold and clear, with four kinds of fish of its own.
An hour and a half down the road is the third, Skookum Bend: 400 metres of a river that salmon and steelhead come up, with sturgeon in its pool.

## Rules in short

- **Tackle.** Rod, reel, main line, float, leader and hook each have a strength in kilograms. In a fight the load on the
  weakest one is shown, and that one breaks. Rods, reels and line wear: a worn blank cannot be mended, the rest can.
- **The rod decides the kind of fishing.** Everybody begins with a float rod. A spinning rod or a bottom rod has to be
  saved up for, and the first of each comes with what one needs for a day.
- **Spinning.** A lure lives only while it moves. How deep it runs follows from how long it sinks and how fast it is wound
  in; the wheel sets the speed. Six lures want six ways of moving, and each has fish of its own. Hunters follow, and take
  it or turn away, often at a stop or a jerk. Lures bring fewer fish than worms, and larger ones.
- **On the bottom** a weight carries the bait far out and holds it there. A feeder brings groundbait along. The bite shows
  at the tip of the rod, and a bell rings. The rod may stand on a rest while its angler walks about. Boilies are for carp.
- **Some old fish** want a lure or a boilie, so that a new rod opens a new part of the lake.
- **The friction brake** gives line when the pull passes its setting. Closed, the leader breaks; open, the fish takes
  all the line or the slack lets it shake the hook out. The wheel has thirty steps: 1 to 29 go from almost free to a little more
  than the weakest part of the tackle holds, at every distance and with any reel, and at 30 the reel is locked. While it is turned a ring shows
  the step. The load bar at the lower edge grows from the middle to both sides, and a mark on each half shows where the brake gives line. Within three rod lengths of the angler a hand on the spool gives line just before something
  would break, at nine tenths, so nothing breaks while a fish is lifted out or brought to the net.
- **A cast** goes back and whips ahead, and the line leaves in the middle of the stroke. A lob under the dock takes half a second, a full throw more than a second.
- **The rod** goes with the eyes: its tip stays near the middle of the picture, held in one hand while one waits and in both while one winds. Raised, it cushions
  more, and its bend stays in view. It goes up and down softly, and slowly with a heavy fish; only the strike starts at once.
- **The reel is heard** at the true speed of the line that runs off, each kind in its own tone.
- **Fish tire.** A fresh one runs until it is out of breath, then pauses, and every run is shorter than the one before. A
  firm brake wears it down, and a rod held to the side of its run turns its head. A spool holds only so much line: a fish
  too large for the brake can take all of it. Led along the surface it draws a wake, and in the last metres it rolls and splashes. The tackle page says how heavy a fish the tackle holds in steady hands; a
  skilled angler lands one twice as heavy.
- **Large fish have to be found.** Shoals hold nothing of trophy size. Seventeen old fish do, each alone at a drowned tree,
  the cliffs, the creek mouth or the edge of the lilies, for four days at a time. Each feeds at its own hour, wants a big
  bait, shows its back at the surface now and then, and is talked of at the lodge. One that gets away goes home and can be tried again.
- **They have names.** The journal gathers what is known of each: its place, its hour and the one bait it really likes.
  Clues come from the talk at the lodge, from seeing it roll, and from having it on the hook. An old fish that is let go
  or gets away keeps its name, its hour and its bait, and grows; one that is kept makes room for another.
- **Letting go pays.** From 0.4 of the usual weight up, a fish let go is marked and brings part of its price. It grows
  in the lake, and catching it again pays for reading the mark.
- **The fish in the hands** is held so that no finger goes through a fin: the hands keep clear of the tail, and a fin that a hand presses on folds. A fish shorter than 12 cm lies on its side on the open palm, where nothing covers it.
  *Look closer* (V) on its card lets it hang in mid-air, large and in an even light, to be turned with the mouse and brought nearer with the wheel;
  a double click shows its side again, and V or Escape gives it back to the hands. For friends it stays in the hands, and the lake does not stop.
- **A lost fish leaves a card:** the pull against the limit over the last seconds, where the brake or the rod should have
  acted, and why it was lost. It is made from what really happened in the fight.
- **The first catch** can be taught, one step at a time, with a small fish that is sure to come.
- **Realism has switches** (Settings): the list of keys, the call at a bite, the load bar, the words in a fight, the
  thoughts about why nothing bites, the card about a lost fish, and how long a day lasts. Whoever does not want to hold the button lets one click wind until the next.
- **Fish** are always somewhere. Each shoal looks for water of the depth, warmth, light and cover that its kind likes,
  changes place through the day, tires of being frightened and comes to groundbait. A bite depends on where the hook
  hangs, the bait, the size of the hook against the mouth, and how easily the leader is seen.
- **Bites** differ by kind: pecks, a sharp pull, a lift, a slow run. Striking at a peck pulls the bait away.
- **The tarn** is reached from the hut, under Rest and travel, once the trail pass is paid. A packer buys and sells there
  as at the hut. The two waters keep their own old fish, marks and orders. Friends fish together at one water, the host's.
- **The river** (`Core/River.cs`, `Current.cs`, `Runs.cs`) is open to an "old hand" at the lodge who buys the licence, from the lake or the tarn under Rest and travel. An outfitter trades there.
  Its water has a speed and a direction at every place and depth: slow at the bed, along the banks and behind boulders, and turning back in the eddy of the pool.
  A float goes with it. The line on the water bows and drags the float, which fish distrust: Q mends the line, and a long rod with a centre-pin reel needs that least.
  A weight rolls until it is heavy enough to hold, and a lure swings across to the near bank. Salmon and steelhead come in waves by the day of the season; every sturgeon goes back, for its full pay.
  A hooked fish that hangs in the current is far heavier than in a lake: one goes along the bank with it, toward slack water. A wading staff opens the far bank. Sources: `Tools/art/river-sources.md`.
  A sturgeon runs down the pool, may jump, and sulks on the bed: then a pull from another side, by the rod or by a few steps along the bank, gets it going again. No tackle pulls harder than the angler's arms, about ten kilograms.
  A salmon or sturgeon of 14 kg or more is not lifted (`Arms.Lies`): the angler kneels and it lies in the shallows; "Look closer" shows all of it.
  What the outfitter does not sell for long gets cheaper, by one per cent a day and forty at most (`Save.Asks`).
- **The water of the river** is drawn from the same current that carries the float. `WaterView` bakes two pictures of it: speed, boils and depth, and the signs of it: standing waves behind stones, seams and white water. `Sound` takes the rush of the river from its speed and nearness.
- **A rowing boat** lies at the dock of Cedar Hollow Lake. An "old hand" at the lodge, the fourth of the steps, can hire it by the day,
  and later buy a boat and an echo sounder. It moves in strokes, has weight and glides on, rides the waves, drifts with the wind,
  and is held by an anchor on ten metres of rope, which finds no hold where the lake is deeper. Rowing, the angler looks ahead and
  pushes the oars. Every rod can be fished from the seat, in the hand or in a holder at the rail. A strong fish tows a boat that
  is not anchored, and that eases the pull on the line. Fish in shallow water shy away from it.
- **What the boat is for:** five places far out hold a few of the old fish, where no cast from the bank reaches. It does not bring
  more fish per hour: with its rent paid a day in the boat earns about as much as one on the bank.
- **The echo sounder** shows the depth, how hard the bed is, and the arches of what swims below, never of what kind.
- **The boat is back at the dock** at midnight, after sleep, and from the menu when somebody is stuck. The tarn has none.
- **Three animals live here too,** each some minutes at a time and a few times a day at most. An osprey circles, hovers, dives and
  sometimes gets its fish. Black-tailed deer come to the edge to drink at dawn and dusk, lift their heads when somebody comes
  near, and run if one comes closer. An otter swims, dives and eats what it catches, and the fish around it keep away for some
  minutes. When and where they come follows from the lake and the day alone, so friends see the same ones at the same place.
- **When nothing bites**, the angler notices something after a while, and it is always a true reason.
- **One day lasts one hour,** unless the settings say otherwise. Weather, wind, pressure and the warmth of the water follow the hour and the day.
- **For now nothing has a price.** Everything at the hut is free and fish bring no money, until the rewards and the hours they take
  have been worked out anew. `Prices.On` in `Core/Prices.cs` turns money back on; what this file says about money holds then. The balance
  of a save stays as it is, and a copy from before is kept beside it (`save.json.before-free`). Started with the word `-prices`, the same build has prices and
  locks. Give it a save folder of its own (`XDG_CONFIG_HOME`), as the menu entry "Cedar Hollow Fishing (with prices)" does.
- **For now nothing is locked either:** `Locks.On`, beside it, says whether the steps at the lodge open anything. The standing itself is counted as ever.
- **Money** comes from fish: the market pays by kind, weight and class. Each water's shop asks for three things a day, and pays more for them than the market:
  two are fish of its own water, and one, for whoever has the pass, is a fish of the other, to be carried there in the keepnet.
  A kilogram of a fine fish brings three times what one of a good fish does, one of a trophy twelve times, and one of a young fish less than half.
  With every step at the lodge the market pays eight percent more than to a newcomer, and the kitchen more still.
  Better tackle hardly changes what an ordinary hour brings: it is the large fish it can hold that pay for it. There is no shop for real money, and there will be none.
- **Every water's shop has two parts.** The common shelf holds all that the ordinary fish of that water need, cheap and for everybody. The case
  beside it (`Case` in `Core/Tackle.cs`) holds a few dear things, shown from the first day with their price and what each of them opens: the plug rod, the heavy carp rods
  and big reels, bite alarms, the sounder and a boat of one's own at Cedar Hollow; at Marten Tarn an ultralight rod and reel, a canvas camp to sleep in, a box for tying
  flies, chest waders, a float tube, and a pack mule that carries fish to whoever ordered them; at the river a long drift rod with its centre-pin reel, a salmon set and a sturgeon set. `Sold` says which shop has a thing.
- **Waders** (`Lake.Waders`) take one out to 1.1 m of water instead of 0.65 m, with slower steps the deeper it gets. Whoever stands that low is noticed less by wary fish.
- **A second rod** needs bite alarms, a bottom rod and a second reel. R puts the rod on its rest, and the other rod comes into the hands with what was tied to it.
  The one on the bank waits with a hard bait: only fish from 1.5 kg on take it, old ones gladly. Its alarm sounds from where it lies, and R there takes it up; the right
  button strikes at once. Only one rod fights at a time, and a friend sees both. `Trip.Runs` holds the rules, `Tools/check second` the numbers.
- **The float tube** (`Core/Tube.cs`) lies at the edge of the tarn, beside the granite. One sits in it with the hands free for the rod and kicks with fins: 0.45 m/s
  ahead, 0.64 backwards. Wind carries it off and turns its back to itself, and there is no rest for a rod. The great trout of the middle hardly notice it.
- **A lost fish costs hook and leader,** or the lure, and nothing else. Whoever has no bait and no money gets ten worms at the hut in the morning, with a hook,
  a leader and a float if those are gone too.
- **What it is tuned to:** the first rod or reel after about 25 minutes, the common shelf after some 7 or 8 hours, the first thing out of the case at about
  hour 7, then one every 6 hours, waders at about hour 34, bite alarms at 44, a boat of one's own at 52, the float tube at 78, and all of it after some 96 hours,
  the dearest rod last. An hour brings about $130 in the first ten, $270 up to hour 20 and $450 after hour 100, mostly by orders and old fish; a second rod on the
  bank brings half as much again as one alone. `Tools/check career` plays it through and says which of these targets hold. The middle career keeps to all of them;
  single ones, by luck with the first big fish, have the shelf complete after 4 hours or only after 15.
- **Three houses make the tackle.** Wrenfield: cork, green lacquer, brass, and names with length and purpose. Mizunara: light and exact, one accent
  colour, model codes. Coldiron: black and steel, length and test curve. All three are invented, on the patterns of real catalogues.
- **Standing at the lodge** grows with what one has caught, never with money or time alone. Ten steps, each with three
  deeds (kinds, fine fish, old fish, orders, a weight), of which any two are enough. They open the trail pass, the boats,
  more talk, better pay, and larger orders, but never tackle. From Master on there is other talk in the evening than in the morning, about eight old fish instead of five. The last five are honours. It is worked out from the journal, so older saves have it at once.
- **Days differ.** On about three days in four something feeds the fish for some hours: mayflies in the evening, flying ants
  at noon, small fish along the shore in the morning, worms after a night of rain, cottonwood fluff, crayfish after sunset.
  What looks like it is taken sooner and by larger fish, and other baits less. The lodge tells of it in the morning. Old fish keep to their own bait.
- **Together:** two to four anglers on one lake. One opens the lake and gives the others a code. Everybody keeps their own
  tackle, money and fish; the host's computer moves the fish and the clock.
- **Friends' boats.** Each angler has a boat in a colour of its own, and sees the others row, anchor and fish from theirs. Two in one boat is not possible.
- **Together there is more to do.** The kitchen has a large order that all fill, and pays each by what they brought. The
  heaviest fish of the day wins a prize at midnight. A friend who stands beside a tiring fish can net it sooner than its
  own angler could.

## Where things are

| Path | What |
| --- | --- |
| `Assets/Scripts/Core/` | The simulation, plain C# without Unity: `Lake` (shape, depth, plants of the water one is at; `Tarn` is the shape of the second), `Sky` (sun, weather, water warmth), `Species`, `Shoals`, `Tackle` (goods, wear), `Fight` (a hooked fish on a line), `Trip` (one angler, from cast to net; `Spin` is its half for lures; `World` is what all share), `Boat` (lines of the hull, strokes, drift, anchor, where it can go), `Swell` (the waves it rides, the same as the drawn ones), `Sounder` (what the echo sounder hears), `Lore` (names, places, hours and tales of the old fish, marks), `Loss` (why a fish got away), `Chart` (the depth map's picture), `Bones` (how an angler's body bends: hands around a rod, a reel, an oar or a fish, legs on a thwart), `Save`, `Party`, `Board` (the common order and the prize), `Standing` (the steps at the lodge), `Rise` (what a day brings to eat), `Animals` (when the osprey, the deer and the otter come, and their ways) and `Router` (fishing together) |
| `Assets/Scripts/View/` | What is seen and heard: `Game` (runs it all), `Landscape` (with `Camp`, the packer's tent), `Grow` and `Crowd` (plants), `SkyView`, `WaterView`, `FishView` (draws the mesh that `Core/FishShape` makes from a tracing), `Aloft` (the fish in mid-air), `RodView`, `Walker`, `Hud`, `Helps` (the switches), `Lesson`, `LossView`, `Rigs` (lures, weights and the rod rest), `Menu` (with `Counter`, the shop), `Goods` (the items' pictures, and the colours of rod and reel), `Sound`, `Person`, `MateView` and `Company` (the other anglers), `BoatView` (the boat, made in code from the lines in `Boat`, with oars, ropes and the angler's own legs), `EchoView` (the echo sounder's picture), `Wildlife` with `OspreyView`, `DeerView` and `OtterView` (the animals: `Mould` makes their bodies out of soft shapes when the game starts), `Tour` (plays by itself from a list of steps) |
| `Assets/Resources/Shaders/` | Sky, ground, water, plants and things, fish, animals (fur and feathers), line. They share `Common.hlsl` |
| `Assets/Resources/Art/` | Leaves painted by `Tools/art/plants.py`; reeds, water weed, lily pads and boughs of cedar, made with FLUX and cut out by `Tools/art/cutouts.py`; the mountains, the clouds, the far trees and shrubs, and the boards. Where they come from: `Tools/art/scenery-sources.md` |
| `Assets/Resources/People/` | The four anglers, with bones and clothes, made by `Tools/art/person.py` from MakeHuman's free bodies; `person.json` says who they are and what they wear. The player's own arms (`arm*`), which are always near the eye, are another matter: `Tools/art/arms` builds them from the inside out, the skin over the bones and muscles of an anatomical scan; how, and from what: `Tools/art/arms/sources.md`. `Core/Arms` moves them, `Core/ArmsFish` and `Core/FishHold` lay them around a fish and fold its fins, `View/ArmsView` draws them |
| `Assets/Resources/Fish/` | The 21 fish: for each a tracing (`.json`), its colours, its outline and its scales, made by `Tools/art/fish.py`. Where the pictures come from: `Tools/art/fish-sources.md` |
| `Assets/Resources/Goods/` | A picture of every item in the shop and the tackle box, painted by FLUX from `Tools/art/goods_prompts.py` and made by `Tools/art/goods.py`. The two boats and the echo sounder are pictures taken in the game |
| `Assets/Editor/` | `Build` (settings and builds), `KitMaker` (turns the downloaded scenery into game assets) |
| `Tools/art/` | `assets.json` lists the free models and textures (all CC0, but for the bones and muscles, see Credits), `fetch.py` downloads them, `lighten.py` makes trees light enough to draw, `plants.py`, `cutouts.py`, `fish.py`, `mountains.py`, `clouds.py`, `trees.py` and `boards.py` make the pictures in `Assets/Resources`; `arms/arms.sh` builds the player's arms |
| `Tools/check/` | Simulated anglers, without Unity |
| `Tools/local/` | Scripts for building and testing on a PC |

Downloaded models and everything made from them stay out of the repository. Without them the game still runs, with
plants and ground of its own making.

## Building and testing

```
python3 Fishing/Tools/art/fetch.py            # once: downloads the scenery, about 1.6 GB
Fishing/Tools/local/build.sh fresh            # the first time, and after changes to scenery, settings or shaders
Fishing/Tools/local/build.sh                  # after changes to code
Fishing/Tools/local/look.sh                   # the game walks around the lake by itself and takes pictures
Fishing/Tools/local/friends.sh                # two games at once, one the guest of the other
Fishing/Tools/local/keep.sh                   # copies a good build to ~/Games/CedarHollow and puts it in the desktop's menu
dotnet run --project Fishing/Tools/check -c Release          # bites, fights and the lake, with simulated anglers
dotnet run --project Fishing/Tools/check -c Release party    # fishing together, over real connections
dotnet run --project Fishing/Tools/check -c Release free     # without prices and locks: nothing is refused, nothing is paid (all other checks run with both)
dotnet run --project Fishing/Tools/check -c Release scale    # only the checks of large fish, tackle and places
dotnet run --project Fishing/Tools/check -c Release lives    # only the old fish, marks, lost fish and the lesson
dotnet run --project Fishing/Tools/check -c Release ways     # spinning and bottom fishing: not part of the first line, about a minute
dotnet run --project Fishing/Tools/check -c Release tarn     # the second water, the way there and its fish; with `wide` it prints a map
dotnet run --project Fishing/Tools/check -c Release river    # the third water: parts `shape`, `drift`, `fish`, `fights`
dotnet run --project Fishing/Tools/check -c Release lodge    # standing, orders and what the days bring to eat; not part of the first line
dotnet run --project Fishing/Tools/check -c Release animals  # the osprey, the deer and the otter: where they go, how fast, and that two computers agree
dotnet run --project Fishing/Tools/check -c Release boat     # the rowing boat: rowing, drift, anchor, towing, saves, two players; parts: `row`, `fish`, `lodge`
dotnet run --project Fishing/Tools/check -c Release hands    # the player's arms: bones against X-rays, joints, skin and bones in every hold, what bends keep of their volume; with `all` also the numbers. It also tries all 15 fish at 10 sizes, from the smallest that can be caught to the largest: no triangle of a hand may cross one of the fish, and at least two thirds of its side must be seen from the player's eye (`hands seen`). `hands fins 40` tries 40 sizes, `hands one perch 0.3` tells of one
dotnet run --project Fishing/Tools/check -c Release career 120 5  # five kinds of anglers on five lakes for 120 hours: what they earn, buy and reach, and whether the targets for the rewards hold; 7 minutes. A third word writes it to a file for `judge file`, a fourth is the number of the first lake
dotnet run --project Fishing/Tools/check -c Release rates 64      # what an hour of every way of fishing brings with three grades of tackle, and that none pays 1.5 times another
dotnet run --project Fishing/Tools/check -c Release waders   # what waders bring: the same mornings from the bank, in boots and in waders
dotnet run --project Fishing/Tools/check -c Release second   # a second rod on its rest: rules, messages, and what it brings beside the one in the hands
dotnet run --project Fishing/Tools/check -c Release tube     # the float tube: kicking, wind, the shore, and what it brings against the bank
dotnet run --project Fishing/Tools/check -c Release shelves   # the shelf and the case of each shop, somebody without money, and that prices and locks are off in the game
dotnet run --project Fishing/Tools/check -c Release fights   # who lands how large a fish with which tackle
dotnet run --project Fishing/Tools/check -c Release days 6   # an ordinary player's first days: money and wear
```

`look.sh` takes a list of steps (see `Tour`). For the boat: `boat in`, `boat at x z heading`, `boat look turn down`, `row ahead turn seconds`, `anchor`,
`sounder`, `windy 4`, `boat state`, `boat home`, and `watch boat right up ahead angle` for a camera beside it (`watch mate …` for a friend's).
The water is cut out of the hull in `Water.shader` by the same lines as in `Boat`: change them in both places. Take pictures with one game at a
time; of two games with pictures at once neither may draw its water.

## Fishing together, in detail

Plain TCP between the computers, one port from 27180 to 27195. The code holds the host's address, the port and a random
key that is new each time; after five wrong keys an address is not heard again. Codes for friends in the same home work
at once. For friends elsewhere the host can let the game ask the router (by UPnP) to open that one port; it is closed
again with the lake, and after eight hours at the latest on routers that keep time. Behind a provider that shares one
address among many homes this cannot work.

## What comes next

More waters: a new one needs a number in `Lake.Names`, a shape like `Tarn`, and its kinds at the end of `Species.All`.

## Credits

The player's own arms are built over bones and muscles from BodyParts3D, © The Database Center for Life Science licensed under
CC Attribution 4.0 International. They were changed: scaled by 1.07, the thumb set into the middle of its flesh, new skin fitted over
them. The game says so too, under Settings. Everything else that was not made here is CC0 or in the public domain; the
lists are in `Tools/art/*-sources.md` and `Tools/art/arms/sources.md`.
