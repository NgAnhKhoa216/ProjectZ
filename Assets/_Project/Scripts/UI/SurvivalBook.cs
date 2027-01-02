using System;
using System.Collections.Generic;
using System.Linq;
using ProjectZ.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProjectZ.UI
{
    /// <summary>
    /// The guide book. Every chapter is two pages of an open book. How to walk, eat and treat wounds is always there.
    /// Everything else is only written down when the player has fought, found or seen it.
    /// </summary>
    internal sealed class SurvivalBook : VisualElement
    {
        private const float BookWidth = 1080f, BookHeight = 608f, PageWidth = 462f;

        private static readonly Color Ink = new Color(0.16f, 0.12f, 0.09f);
        private static readonly Color PaleInk = new Color(0.36f, 0.29f, 0.22f);
        private static readonly Color Red = new Color(0.52f, 0.13f, 0.08f);

        private readonly List<(string Name, Action<VisualElement> Left, Action<VisualElement> Right)> chapters;
        private readonly List<Label> tabs = new List<Label>();
        private readonly VisualElement left = CreatePage(52f);
        private readonly VisualElement right = CreatePage(566f);
        private readonly Label number;
        private readonly ContentCatalog catalog;
        private int open = -1;
        private int shownVersion;

        /// <param name="onClose">Null when something else closes it. Otherwise it is the book of the menu, which can also be emptied.</param>
        /// <param name="catalog">All things of the game, or null where nobody knows them.</param>
        public SurvivalBook(Action onClose, ContentCatalog catalog)
        {
            this.catalog = catalog;
            chapters = new List<(string, Action<VisualElement>, Action<VisualElement>)>
            {
                ("First day", WriteBeginning, WriteKeys), ("Your body", WriteBody, WriteNeeds), ("The dead", WriteDead, WriteWorseDead), ("Animals", WriteAnimals, WriteHunters), ("Places", WriteTraps, WritePlaces),
                ("Guns", WriteGuns, WriteBigGuns), ("Fire", WriteThrown, WriteFire), ("Cars", WriteCars, WriteDriving), ("Weather", WriteWeather, WriteNight), ("Building", WriteBuilding, WriteTeam)
            };
            if (catalog != null) chapters.Insert(1, ("Things", page => WriteThings(page, true), page => WriteThings(page, false)));
            style.flexGrow = 1f;
            style.alignItems = Align.Center;
            style.justifyContent = Justify.Center;

            var book = new VisualElement();
            book.AddToClassList("z-book-paper");
            book.style.width = BookWidth;
            book.style.height = BookHeight;
            book.style.flexShrink = 0f;
            Add(book);
            book.Add(left);
            book.Add(right);

            // Bookmarks along the upper edge.
            VisualElement marks = UiStyle.CreateLine();
            marks.style.position = Position.Absolute;
            marks.style.left = 58f;
            marks.style.top = -6f;
            for (int i = 0; i < chapters.Count; i++)
            {
                int chapter = i;
                Label tab = UiStyle.CreateHead(chapters[i].Name.ToUpperInvariant(), 15, TextAnchor.MiddleCenter);
                tab.pickingMode = PickingMode.Position;
                tab.AddToClassList("z-bookmark");
                tab.style.width = 950f / chapters.Count - 6f;
                tab.style.height = 27f;
                tab.style.marginRight = 6f;
                tab.RegisterCallback<PointerDownEvent>(_ => Open(chapter));
                tabs.Add(tab);
                marks.Add(tab);
            }

            book.Add(marks);
            VisualElement foot = UiStyle.CreateLine();
            foot.style.position = Position.Absolute;
            foot.style.left = foot.style.right = 52f;
            foot.style.bottom = 26f;
            foot.style.justifyContent = Justify.SpaceBetween;
            foot.Add(CreateLink("<  Back", () => Open(open - 1)));
            foot.Add(number = Write("", 13, PaleInk));
            foot.Add(CreateLink("Next  >", () => Open(open + 1)));
            book.Add(foot);
            if (onClose != null)
            {
                Button close = UiStyle.CreateButton("Close the book", onClose, true);
                close.style.width = 180f;
                Button forget = UiStyle.CreateButton("Empty the book", () =>
                {
                    Knowledge.Forget();
                    Refresh();
                });
                forget.style.width = 180f;
                forget.style.marginRight = 12f;
                VisualElement below = UiStyle.CreateLine();
                below.style.marginTop = 14f;
                below.Add(forget);
                below.Add(close);
                Add(below);
            }

            RegisterCallback<WheelEvent>(wheel => Open(open + (wheel.delta.y > 0f ? 1 : -1)));
            Open(0);
        }

        public void Open(int chapter)
        {
            chapter = Mathf.Clamp(chapter, 0, chapters.Count - 1);
            if (chapter == open && shownVersion == Knowledge.Version) return;
            open = chapter;
            shownVersion = Knowledge.Version;
            left.Clear();
            right.Clear();
            chapters[open].Left(left);
            chapters[open].Right(right);
            number.text = $"{open * 2 + 1} - {open * 2 + 2}";
            for (int i = 0; i < tabs.Count; i++)
            {
                tabs[i].style.backgroundColor = i == open ? Red : new Color(0.3f, 0.23f, 0.17f);
                tabs[i].style.color = i == open ? new Color(0.97f, 0.92f, 0.8f) : new Color(0.78f, 0.7f, 0.56f);
            }
        }

        /// <summary>Writes down what was learned while it lies open, or since it was closed.</summary>
        public void Refresh() => Open(open);

        // ---- The pages ----

        /// <summary>A picture of everything that was picked up once, and an empty place for everything else.</summary>
        private void WriteThings(VisualElement page, bool isLeft)
        {
            const int columns = 6;
            const float size = 70f;
            var all = new List<ItemConfig>();
            for (byte id = 1; catalog.ItemAt(id) != null; id++) all.Add(catalog.ItemAt(id));
            int half = (all.Count + 1) / 2;
            if (isLeft) Head(page, "What you have found");
            else Head(page, $"{all.Count(item => Knowledge.Has(Tutor.NameOf(item.name)))} of {all.Count}");
            Label about = Write(isLeft ? "Point at a picture." : "", 14, PaleInk);
            VisualElement line = null;
            List<ItemConfig> shown = (isLeft ? all.Take(half) : all.Skip(half)).ToList();
            for (int i = 0; i < shown.Count; i++)
            {
                if (i % columns == 0)
                {
                    page.Add(line = UiStyle.CreateLine());
                    line.style.marginBottom = 7f;
                }

                ItemConfig item = shown[i];
                bool isKnown = Knowledge.Has(Tutor.NameOf(item.name));
                VisualElement photo = Photo(size);
                photo.style.marginRight = 7f;
                photo.pickingMode = PickingMode.Position;
                if (isKnown && item.Picture != null) photo.style.backgroundImage = item.Picture;
                else photo.Add(Question(size));
                photo.RegisterCallback<PointerEnterEvent>(_ => about.text = isKnown ? $"{item.DisplayName.ToUpperInvariant()}   {ItemInfo.KindOf(item, catalog)}.  {ItemInfo.TextOf(item, catalog)}" : "You have not found this one yet.");
                line.Add(photo);
            }

            about.style.marginTop = 8f;
            page.Add(about);
        }

        private static void WriteBeginning(VisualElement page)
        {
            Head(page, "If you read this, you are still alive");
            Text(page, "Good. Most people were not that lucky. The first pages are mine. The rest is empty: you write it yourself, with everything you fight, find and see.");
            Point(page, "You start with what you grab.", "The crash axe of the plane, a crowbar on the beach, or a fire extinguisher. They never break. Guns: police, checkpoints, camps, dead cops.");
            Point(page, "Do not fight everything.", "Crouch and walk around them. From behind, a blade kills most of them with one stab.");
            Point(page, "Search everything.", "What you find lies below your bag. Eat, drink or bandage straight out of a box, or drag things up, down, or onto your body. What is there changes places. F takes all. An open door or drawer means that nothing is left.");
            Point(page, "Make a bag first.", "Pockets hold only four things. Three pieces of cloth make a small bag.");
            Point(page, "STORY MODE", "Find the parts of the radio in the police station, call for help, and hold out until the helicopter lands.");
            Point(page, "ENDLESS SURVIVAL", "Nobody comes for you. Count the days.");
            Point(page, "Every level gives one point.", "Open the bag and press + on what you want to be better at.");
        }

        private static void WriteKeys(VisualElement page)
        {
            Head(page, "What your hands do");
            Keys(page, ("W A S D", "walk"), ("Shift", "run, which they hear"), ("Ctrl", "walk slowly and quietly"), ("C", "crouch"), ("Space", "jump, climb, go through a window"),
                ("Mouse", "look and aim"), ("Left button", "shoot or strike"), ("Right button", "aim well. With a blade: a strong blow"), ("Z, wheel button", "push. Hold it: block what reaches for you"), ("R", "reload"), ("Q, wheel", "change between your two weapons"),
                ("E", "search, open doors, get in a car"), ("F", "light"), ("V", "hold to aim, let go to throw"), ("1 to 8", "use what is in the bag"), ("I  H  T  M", "bag, health, crafting, map"), ("B", "build"), ("G", "this book"));
        }

        private static void WriteBody(VisualElement page)
        {
            Head(page, "Wounds");
            Text(page, "Press H and look at the body. Every part can be hurt, and every wound needs something else.");
            Known(page, "Bleeding", "You have not bled yet. You will.", "Bleeding", "Red. It kills you within minutes. Press a bandage on it, or anything made of cloth.");
            Known(page, "Infection", "Nothing has bitten you yet.", "Bites and dirty wounds", "They get infected. Clean them with disinfectant before the fever starts.");
            Known(page, "Fracture", "You have not broken anything yet.", "Broken legs and arms", "Purple. From falls and bear traps. A splint holds the bone. Until then you limp and cannot run.");
            Point(page, "Pain", "Painkillers let you run and aim again for a while. They heal nothing.");
            Known(page, "Down", "You have not been down yet.", "On the ground", "When you go down you have one minute and a last pistol. A bandage gets you up, or a friend does.");
        }

        private static void WriteNeeds(VisualElement page)
        {
            Head(page, "Food, water and sleep");
            Point(page, "One day is 40 minutes long.", "You need about two meals and three bottles of water for it.");
            Point(page, "Hunger and thirst", "At zero they take your health. Without water you are out of breath much sooner.");
            Point(page, "Meat", "Skin a dead animal with E. Cook it with wood: raw meat hardly fills you.");
            Point(page, "Sleep", "Only at night, in a bed, and with no zombie near. It passes the night and heals you.");
            Point(page, "Warmth", "Wet clothes and wind make you cold. First you shake, then you cough, and they hear that. Houses and campfires help.");
            Point(page, "Armour", "Body armour and a helmet take a part of every bite. Wear them by using them in the bag.");
        }

        private static void WriteDead(VisualElement page)
        {
            Head(page, "The dead: the common ones");
            Entry(page, "Walker", "WALKER", 122f, "Slow, and everywhere. One is nothing. Ten in a narrow street are the end. Its arms go up before it strikes: step back, then hit it.", ("Speed", 1), ("Strength", 3), ("Health", 2));
            Entry(page, "Runner", "RUNNER", 122f, "Wears a red hood. It is faster than you walk, and nearly as fast as you run. Do not flee. Stop, aim, and shoot it early.", ("Speed", 4), ("Strength", 2), ("Health", 1));
            Entry(page, "Screamer", "SCREAMER", 122f, "White as a ghost. When it sees you it screams, and everything within 30 metres comes. Kill it first, and quietly.", ("Speed", 2), ("Strength", 1), ("Health", 1));
        }

        private static void WriteWorseDead(VisualElement page)
        {
            Head(page, "The dead: run");
            Entry(page, "Tank", "TANK", 114f, "A mountain of meat. Nothing pushes it back. Only shots in the head hurt it much. Keep walking and never stand in a corner.", ("Speed", 1), ("Strength", 5), ("Health", 5));
            Entry(page, "Bloater", "BLOATER", 114f, "Full of gas. When it dies it bursts and hurts everything within 3 metres: you, your walls, and the other dead.", ("Speed", 1), ("Strength", 4), ("Health", 3));
            Entry(page, "Stalker", "STALKER", 114f, "Comes only at night, and makes no sound at all. Look for two orange eyes.", ("Speed", 4), ("Strength", 3), ("Health", 2));
            Entry(page, "Lurker", "LURKER", 114f, "Black, silent, and only out at night. It creeps up when you turn your back, search a box or bandage a wound. Look at it and it freezes, but not for long. Go near and it attacks.", ("Speed", 3), ("Strength", 4), ("Health", 2));
        }

        private static void WriteAnimals(VisualElement page)
        {
            Head(page, "Animals: prey, and packs");
            Entry(page, "Deer", "DEER", 104f, "Runs from every noise, and never fights. Good meat. Sneak, or take a rifle.", ("Speed", 5), ("Strength", 0), ("Health", 2));
            Entry(page, "Rabbit", "RABBIT", 104f, "One bite of meat, and hard to hit. Still better than an empty can.", ("Speed", 4), ("Strength", 0), ("Health", 1));
            Entry(page, "Wolf", "WOLF", 104f, "Never alone. They live in the woods in the west and the north. Get into a house and close the door.", ("Speed", 4), ("Strength", 2), ("Health", 2));
            Entry(page, "Bear", "BEAR", 104f, "Do not come near it. The sick ones, with open ribs, come to you.", ("Speed", 3), ("Strength", 5), ("Health", 5));
        }

        private static void WriteHunters(VisualElement page)
        {
            Head(page, "Animals: leave them alone");
            Entry(page, "Boar", "BOAR", 112f, "Lowers its head, and then it runs in a straight line. Step aside at the last moment. If it hits a tree, it needs a while. That is your chance.", ("Speed", 5), ("Strength", 4), ("Health", 3));
            Entry(page, "Leopard", "LEOPARD", 112f, "You do not hear it, and you cannot outrun it. Stand still, aim, and shoot: it does not take much.", ("Speed", 5), ("Strength", 3), ("Health", 2));
            Entry(page, "Snake", "SNAKE", 112f, "When it rattles, walk back. Its venom infects the leg at once. Disinfectant stops it, a bandage alone does not.", ("Speed", 1), ("Strength", 1), ("Health", 1));
            Point(page, "Meat", "Skin them with E. All of them can be eaten, even the snake. Cook it first.");
        }

        private static void WritePlaces(VisualElement page)
        {
            Head(page, "How we all came here");
            Known(page, "Plane", "You have not been there yet.", "The plane", "Flight 417 lies in the north, in three pieces. The luggage is spread over the field. Somebody should look through it.");
            Known(page, "Ship", "You have not been there yet.", "The ship", "It ran onto the beach in the east. Its hold is open. The crew never came out.");
            Known(page, "Harbour", "You have not been there yet.", "The harbour", "Containers and halls. Much scrap, wood and fuel, and hardly a place to hide.");
            Known(page, "Villages", "You have not been there yet.", "The villages", "At the lake and in the south. Every house has a kitchen, and every kitchen had food once.");
            Known(page, "Industry", "You have not been there yet.", "Industry, far north", "Power plant, factory, warehouse, auto shop, and an army base with an armory.");
            Known(page, "South town", "You have not been there yet.", "South town", "Prison, mall, high school, pharmacy, and the police headquarters. Full of food and guns, and full of them.");
            Point(page, "Ladders", "On many flat roofs you are safe. They cannot climb, but they wait.");
            Point(page, "What is where", "Fridges hold food and water, wardrobes cloth, bathrooms medicine, sheds and racks scrap and wood, lockers bullets.");
        }

        private static void WriteTraps(VisualElement page)
        {
            Head(page, "What waits in the woods");
            Entry(page, "BearTrap", "BEAR TRAP", 116f, "Hunters left them in the woods. It holds your leg until you have pulled it open, and the noise calls the dead. You can take it with you: press B, point at it, and press F.");
            Known(page, "Radar", "You have not been there yet.", "The radar", "In the south east, behind a fence. Soldiers held it to the end. Their boxes are still there.");
            Known(page, "Camp", "You have not been there yet.", "The camp", "Sharpened trunks in the south west, around a lookout. From up there a rifle reaches far.");
            Known(page, "Bunker", "You have not been there yet.", "The bunker", "Under a hill in the north west. A laboratory. Something broke there one night, and by the morning nobody inside was a person any more. It began here.");
        }

        private static void WriteGuns(VisualElement page)
        {
            Head(page, "Guns");
            Text(page, "The stronger the gun, the further away they hear it. Every shot is a dinner bell.");
            Entry(page, "Pistol", "PISTOL   9mm", 94f, "Good enough to begin with. Heard 22 m away.", ("Damage", 2), ("Range", 2), ("Noise", 1));
            Entry(page, "Smg", "SMG   9mm", 94f, "Empties itself in three seconds. Short bursts. 28 m.", ("Damage", 1), ("Range", 2), ("Noise", 2));
            Entry(page, "Shotgun", "SHOTGUN   shells", 94f, "One shot, one hole in the crowd. Only up close. 42 m.", ("Damage", 4), ("Range", 1), ("Noise", 3));
            Entry(page, "Assault", "ASSAULT RIFLE   rifle rounds", 94f, "The best one for a horde. 46 m.", ("Damage", 3), ("Range", 3), ("Noise", 3));
        }

        private static void WriteBigGuns(VisualElement page)
        {
            Head(page, "Big guns, blades and a saw");
            Entry(page, "Hunting", "HUNTING RIFLE   rifle rounds", 94f, "Goes through two of them. 58 m.", ("Damage", 4), ("Range", 4), ("Noise", 4));
            Entry(page, "Sniper", "SNIPER RIFLE   rifle rounds", 94f, "Five shots, and the whole town knows where you are. 75 m.", ("Damage", 5), ("Range", 5), ("Noise", 5));
            Entry(page, "Chainsaw", "CHAINSAW   fuel", 94f, "Hold the button. Also fells trees. A fuel can fills it. 45 m.", ("Damage", 5), ("Range", 1), ("Noise", 3));
            Entry(page, "Blade", "KNIFE, MACHETE, BAT, AXE", 94f, "Silent. All but the knife break one day. The right button is a strong blow that throws them back.", ("Damage", 2), ("Range", 1), ("Noise", 0));
            Text(page, "Aim with the right button. A steady hand hits the head four times as often.");
        }

        private static void WriteThrown(VisualElement page)
        {
            Head(page, "What you can throw");
            Text(page, "Hold V and you see where it lands. Let go, and it flies. A wall stops it, a window does not. Click twice on one in the bag to throw that one next.");
            Entry(page, "Molotov", "MOLOTOV COCKTAIL", 112f, "One bottle of liquor and one piece of cloth. The ground burns for a quarter of a minute, and so does everything that walks through it.", ("Damage", 3), ("Range", 3), ("Noise", 2));
            Entry(page, "Grenade", "GRENADE", 112f, "Two seconds, then 6 metres of nothing. It takes legs, walls and windows, and yours too. Soldiers and cops had them. Heard 65 m away.", ("Damage", 5), ("Range", 4), ("Noise", 5));
            Entry(page, "GasBomb", "GAS BOMB", 112f, "Two disinfectants and two pieces of scrap. A green cloud that chokes them and makes them slow. Nearly silent. Do not stand in it.", ("Damage", 3), ("Range", 4), ("Noise", 1));
        }

        private static void WriteFire(VisualElement page)
        {
            Head(page, "Fire");
            Known(page, "Fire", "Find something that burns.", "The dead do not feel it.", "They go on walking until they fall, and they set each other on fire. One bottle into a narrow street stops a horde. One bottle in front of your feet ends you.");
            Known(page, "Fire", "Find something that burns.", "If one of them burns", "do not let it touch you. Its fire jumps over.");
            Known(page, "Fire", "Find something that burns.", "If you burn", "walk out of the flames. It goes out after two seconds. Then look at your wounds.");
            Known(page, "Fire", "Find something that burns.", "Liquor", "Houses, motels, diners and the church have it. It also helps against pain, but then you have no bottle to throw.");
            Known(page, "Fire", "Find something that burns.", "What still burns", "The plane, some cars, and a house in the villages. Lead them through it, and save a bullet. It also keeps you warm.");
            Known(page, "Fire", "Find something that burns.", "Rain", "makes every fire shorter.");
        }

        private static void WriteCars(VisualElement page)
        {
            Head(page, "What still drives");
            Entry(page, "Sedan", "CAR", 88f, "Fast and light. Stuck in the first deep snow.", ("Speed", 4), ("Strength", 2), ("In snow", 1));
            Entry(page, "Pickup", "PICKUP", 88f, "The best for every day.", ("Speed", 3), ("Strength", 3), ("In snow", 3));
            Entry(page, "Van", "VAN", 88f, "Slow, but its windows hold for a while.", ("Speed", 2), ("Strength", 3), ("In snow", 1));
            Entry(page, "Truck", "TRUCK", 88f, "Drives through a horde and hardly slows down. Drinks fuel, and everybody hears it.", ("Speed", 2), ("Strength", 5), ("In snow", 5));
            Entry(page, "Motorbike", "MOTORBIKE", 88f, "The fastest way out. Hit something, and you fly.", ("Speed", 5), ("Strength", 1), ("In snow", 1));
        }

        private static void WriteDriving(VisualElement page)
        {
            Head(page, "Behind the wheel");
            Keys(page, ("E", "get in and out"), ("W S", "forward, and brake or back"), ("A D", "steer"), ("Space", "handbrake"), ("F", "headlights"));
            Known(page, "Car", "Get into a car first.", "Fuel", "Some tanks are empty. Cans are in garages, fuel stations and factories. Stand next to the car, click on the can in the bag, and do not move until it is empty. They hear the engine, not the can.");
            Known(page, "Car", "Get into a car first.", "Repairs", "Scrap repairs the engine and closes the windows.");
            Known(page, "Car", "Get into a car first.", "They want in", "The dead beat on the glass. Once it is broken, the car protects nobody any more.");
            Known(page, "Car", "Get into a car first.", "Snow", "Keep moving. If you stop in deep snow the wheels dig themselves in. Then rock it: forward, back, forward, back.");
            Known(page, "Car", "Get into a car first.", "Hot and cold days", "Heat wears the engine down at full power. In the cold it takes seconds to start. Do not wait with the key until they are at the door.");
        }

        private static void WriteWeather(VisualElement page)
        {
            Head(page, "The sky");
            Known(page, "Rain", "You have not seen this weather yet.", "Rain", "Makes you wet and cold, but covers your steps. The road gets slippery.");
            Known(page, "Storm", "You have not seen this weather yet.", "Thunderstorm", "Right after the thunder nobody hears a shot. Count, then fire.");
            Known(page, "Fog", "You have not seen this weather yet.", "Fog", "They see half as far. So do you.");
            Known(page, "Heat", "You have not seen this weather yet.", "Heat wave", "You need twice the water. Stay in houses at noon.");
            Known(page, "Snow", "You have not seen this weather yet.", "Snow", "The deeper it gets, the slower everybody is, also the dead. It lies for a while after the last flake.");
            Known(page, "Blizzard", "You have not seen this weather yet.", "BLIZZARD", "Find a roof. You see nothing, you freeze, and no car but a truck gets far. The dead hear and see badly too, if you have no choice.");
        }

        private static void WriteNight(VisualElement page)
        {
            Head(page, "Night, and hordes");
            Text(page, "The sun rises at 6 and sets at 20. At night there are many more of them, and they come for you.");
            Point(page, "Before it gets dark", "Close the doors, build something behind them, and light no lamp at a window.");
            Point(page, "Windows", "They beat the glass in and climb through. A wooden wall in front of a window stops them for a while.");
            Known(page, "Horde", "You have not met one yet.", "Hordes", "Sometimes a whole crowd sets out. You get a warning with the direction. Go the other way, or go up.");
            Known(page, "Night", "You have not lived through a night yet.", "The more you know, the worse it gets", "With your level come more and other dead: bloaters, screamers, runners, stalkers and tanks.");
            Point(page, "Baby or Nightmare", "In Nightmare they are faster and stronger, come more than twice as often, and you get hungry sooner.");
        }

        private static void WriteBuilding(VisualElement page)
        {
            Head(page, "Things you can make");
            Point(page, "Crafting (T)", "Bandages, bags, ammunition, an axe, a bat with nails, splints, cooked meat.");
            Point(page, "Building (B)", "Turn it with the wheel and click. Click again on something damaged to repair it. F takes it down.");
            Point(page, "Walls, doors and barricades", "They hold the dead up. They do not hold them forever.");
            Point(page, "Spike trap", "Hurts everything that walks over it, until it is worn out.");
            Point(page, "Bear trap", "Holds one of them for seven seconds. It breaks your leg as well.");
            Point(page, "Campfire, bed and storage box", "Warmth, a night of sleep, and a place for what does not fit in the bag.");
            Point(page, "Wood", "An axe or a chainsaw fells trees. Scrap lies in factories and warehouses.");
        }

        private static void WriteTeam(VisualElement page)
        {
            Head(page, "You are not the only one");
            Point(page, "Together over LAN", "Up to four people. One makes a room, and the others join with its code. Everybody needs the same version.");
            Point(page, "You wake up apart.", "Look at the map (M). Your friends have a blue arrow. Meet before it gets dark.");
            Point(page, "A friend is down", "Stand next to them and hold on with E. You can also treat their wounds with what is in your bag.");
            Point(page, "Cars", "Everybody else sits in the back. Only the first one drives.");
            Point(page, "Sleep", "The night only passes when all of you lie in a bed.");
            Text(page, "That is all. Close the book, and be quiet.");
        }

        // ---- How things look on paper ----

        private static VisualElement CreatePage(float from)
        {
            var page = new VisualElement();
            page.style.position = Position.Absolute;
            page.style.left = from;
            page.style.top = 34f;
            page.style.bottom = 48f;
            page.style.width = PageWidth;
            page.style.overflow = Overflow.Hidden;
            return page;
        }

        private static Label Write(string text, int size, Color color)
        {
            Label label = UiStyle.CreateText(text, size, TextAnchor.UpperLeft);
            label.style.color = color;
            return label;
        }

        private static void Head(VisualElement page, string text)
        {
            Label head = UiStyle.CreateHead(text.ToUpperInvariant(), 25);
            head.style.color = Red;
            head.style.paddingBottom = 3f;
            head.style.marginBottom = 7f;
            head.style.borderBottomWidth = 2f;
            head.style.borderBottomColor = new Color(0.52f, 0.13f, 0.08f, 0.5f);
            page.Add(head);
        }

        private static void Text(VisualElement page, string text)
        {
            Label label = Write(text, 14, PaleInk);
            label.style.marginBottom = 6f;
            page.Add(label);
        }

        private static void Point(VisualElement page, string title, string text)
        {
            Label head = UiStyle.CreateHead(title, 17);
            head.style.color = Ink;
            head.style.marginTop = 4f;
            page.Add(head);
            Label body = Write(text, 14, PaleInk);
            body.style.marginBottom = 3f;
            page.Add(body);
        }

        /// <summary>A point that is only there when the player knows it.</summary>
        /// <param name="page">Gets it.</param>
        /// <param name="thing">What has to be known.</param>
        /// <param name="how">Written instead, until then.</param>
        /// <param name="title">The title.</param>
        /// <param name="text">The text.</param>
        private static void Known(VisualElement page, string thing, string how, string title, string text)
        {
            if (Knowledge.Has(thing))
            {
                Point(page, title, text);
                return;
            }

            Point(page, "? ? ?", how);
            for (int i = page.childCount - 2; i < page.childCount; i++) page[i].style.opacity = 0.5f;
        }

        private static Label Question(float size)
        {
            Label mark = UiStyle.CreateHead("?", (int)(size * 0.5f), TextAnchor.MiddleCenter);
            UiStyle.Fill(mark);
            mark.style.color = new Color(0.3f, 0.23f, 0.17f, 0.4f);
            return mark;
        }

        /// <summary>An empty frame for a picture.</summary>
        private static VisualElement Photo(float size)
        {
            var photo = new VisualElement();
            photo.AddToClassList("z-photo");
            photo.style.width = photo.style.height = size;
            photo.style.flexShrink = 0f;
            photo.style.backgroundColor = new Color(1f, 0.98f, 0.9f, 0.35f);
            UiStyle.SetBorder(photo, 1f, new Color(0.3f, 0.23f, 0.17f, 0.45f));
            return photo;
        }

        private static void Keys(VisualElement page, params (string Key, string Meaning)[] keys)
        {
            foreach ((string key, string meaning) in keys)
            {
                VisualElement line = UiStyle.CreateLine();
                line.style.height = 29f;
                Label cap = UiStyle.CreateHead(key, 15, TextAnchor.MiddleCenter);
                cap.style.color = Ink;
                cap.style.width = 106f;
                cap.style.height = 23f;
                cap.style.backgroundColor = new Color(1f, 0.97f, 0.88f, 0.4f);
                UiStyle.SetBorder(cap, 1f, new Color(0.3f, 0.23f, 0.17f, 0.75f));
                UiStyle.SetCorners(cap, 3f);
                line.Add(cap);
                Label text = Write(meaning, 14, Ink);
                text.style.marginLeft = 12f;
                line.Add(text);
                page.Add(line);
            }
        }

        /// <summary>A picture like a glued-in photo, with numbers from 0 to 5 as little boxes. Only when the thing with that name is known.</summary>
        private static void Entry(VisualElement page, string picture, string title, float height, string text, params (string Name, int Value)[] values)
        {
            VisualElement line = UiStyle.CreateLine();
            line.style.height = height;
            line.style.marginTop = 6f;
            line.style.alignItems = Align.FlexStart;
            bool isKnown = Knowledge.Has(picture);
            VisualElement photo = Photo(height);
            photo.style.height = height - 6f;
            if (isKnown) photo.AddToClassList($"z-book-{picture.ToLowerInvariant()}");
            else photo.Add(Question(height));
            line.Add(photo);
            if (!isKnown)
            {
                title = "? ? ?";
                text = "Not met and not found yet.";
                values = Array.Empty<(string, int)>();
                line.style.opacity = 0.6f;
            }

            var side = new VisualElement();
            side.style.marginLeft = 12f;
            side.style.flexGrow = 1f;
            side.style.flexShrink = 1f;
            side.style.flexBasis = 0f;
            Label head = UiStyle.CreateHead(title, 18);
            head.style.color = Ink;
            side.Add(head);
            if (values.Length > 0)
            {
                VisualElement row = UiStyle.CreateLine();
                row.style.marginTop = row.style.marginBottom = 2f;
                foreach ((string name, int value) in values)
                {
                    Label what = Write(name, 12, PaleInk);
                    what.style.marginRight = 5f;
                    row.Add(what);
                    for (int i = 0; i < 5; i++)
                    {
                        var box = new VisualElement();
                        box.style.width = box.style.height = 7f;
                        box.style.marginRight = i == 4 ? 12f : 2f;
                        box.style.backgroundColor = i < value ? Red : new Color(0.3f, 0.23f, 0.17f, 0.18f);
                        row.Add(box);
                    }
                }

                side.Add(row);
            }

            side.Add(Write(text, 14, PaleInk));
            line.Add(side);
            page.Add(line);
        }

        private static Label CreateLink(string text, Action onClick)
        {
            Label link = UiStyle.CreateHead(text, 16);
            link.pickingMode = PickingMode.Position;
            link.AddToClassList("z-book-link");
            link.style.color = Ink;
            link.RegisterCallback<PointerDownEvent>(_ => onClick());
            return link;
        }
    }
}
