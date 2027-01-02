using UnityEngine;
using UnityEngine.UI;

namespace LiberSeminum
{
    /// <summary>
    /// Where everything lies on the page of the year. On a wide page the packets and the words stand beside the glade. On an upright one
    /// the glade is drawn smaller and taller, and below it come the words, the hand, the packets with the desk, and the buttons.
    /// </summary>
    public sealed partial class FieldPage
    {
        /// <summary>From 0 on the shortest phone to 1 on a tall one.</summary>
        static float Roomy => Mathf.Clamp01((Sheet.H - 1060) / 440);
        static float PacketH => Mathf.Lerp(122, 150, Roomy);
        static float ButtonH => Mathf.Lerp(58, 74, Roomy);
        static float RoomLeft => Sheet.H - 196 - Mathf.Lerp(112, 190, Roomy) - CardView.H * CardS - PacketH - ButtonH;
        static float GladeH => Mathf.Min(RoomLeft, 740);
        static float AboutH => Mathf.Lerp(112, 190, Roomy) + RoomLeft - GladeH;
        static float AboutY => BY + GladeH + 10;
        static float PacketY => HandY + CardView.H * CardS + 8;
        static float ButtonY => Sheet.H - 14 - ButtonH;

        /// <summary>How large the hand's cards are, and how much smaller a card is while it is carried.</summary>
        static float CardS => Sheet.Tall ? Mathf.Lerp(0.98f, 1.3f, Roomy) : 1;
        static float HeldS => Sheet.Tall ? 0.6f : 0.72f;
        static float HandX => Sheet.Tall ? 14 : 48;
        static float HandW => Sheet.Tall ? 692 : 1040;
        static float HandY => Sheet.Tall ? AboutY + AboutH + 22 : 716;

        // The glade: its corner on the page, its size in its own units, and how many page units one of those is.
        static float K => Sheet.Tall ? 0.7f : 1;
        static float BX => Sheet.Tall ? 10 : 40;
        static float BY => Sheet.Tall ? 134 : 74;
        static float BW => Sheet.Tall ? 1000 : 1160;
        static float BH => Sheet.Tall ? GladeH / K : 612;
        // How far apart trees stand in the far row and in the near one, and where those rows are.
        static float FarGap => Sheet.Tall ? 122 : 142;
        static float NearGap => Sheet.Tall ? 136 : 158;
        static float FarRow => Sheet.Tall ? BH * 0.4f : 250;
        static float NearRow => Sheet.Tall ? BH - 38 : 582;

        static float TrackX => Sheet.Tall ? 24 : 372;
        static float TrackY => Sheet.Tall ? 84 : 44;
        static float TrackW => Sheet.Tall ? 390 : 500;

        const float TileW = 108, DeskX = 450, DeskW = 136, HeapX = 594, HeapW = 112;
        static Vector2 SugarAt => Sheet.Tall ? new Vector2(462, 40) : new Vector2(SideX + 24, 46);
        static Vector2 DeskAt => Sheet.Tall ? new Vector2(DeskX + DeskW / 2, PacketY + PacketH / 2) : new Vector2(SideX + 76, DeskY + 85);
        static Vector2 PacketAt(int i) => Sheet.Tall ? new Vector2(14 + (i + 0.5f) * TileW, PacketY + PacketH / 2) : new Vector2(SideX + 30, 124 + i * 68);
        /// <summary>Where a card may be let go to become compost.</summary>
        static Rect CompostBox => Sheet.Tall ? new Rect(HeapX - 14, PacketY - 14, 200, PacketH + 28) : new Rect(1070, HandY - 20, SideX - 1070, 400);
        static string OpensLater => Sheet.Tall ? "The next\nopens when\nthere is room" : "Your hand is full.\nThe rest open when\nthere is room.";
        static string HandFull => Sheet.Tall ? "Your hand\nis full" : "Your hand is full.\nPlant some cards first.";

        int told = -1, toldPacket = -1; // what a finger pressed last, a tree or a packet
        bool laidAgain, overHeap;
        /// <summary>The plot to tell of: the one under the pointer, or the one that was pressed last.</summary>
        int Look => over_ >= 0 ? over_ : held || chosen || hovered ? -1 : told;

        void FrameTall()
        {
            var frame = Quill.Fill(Root, Quill.Ink, BX - 4, BY - 4, BW * K + 8, GladeH + 8).transform;
            Quill.Fill(frame, new Color32(0xD9, 0xA8, 0x3A, 255), 1, 1, BW * K + 6, GladeH + 6);
        }

        static Text Rimmed(Text t)
        {
            var rim = t.gameObject.AddComponent<Outline>();
            rim.effectColor = Flourish.DarkRim;
            rim.effectDistance = new Vector2(1.6f, 1.6f);
            return t;
        }

        void BindTall()
        {
            bossPlate = Quill.Fill(glade, new Color(0.12f, 0.07f, 0.04f, 0.62f), 170, 0, 660, 92).gameObject;
            bossName = Quill.Write(glade, Quill.Roman, 36, Quill.Cream, TextAnchor.MiddleCenter, 100, 6, 800, 46);
            bossName.gameObject.AddComponent<Shadow>().effectColor = Color.black;
            bossGauge = new Gauge(glade, Quill.Rubric, 200, 56, 600, 24);
            banner = Quill.Picture(glade, "banner", 30, 104, 940, 184, 24).rectTransform;
            bannerFade = banner.gameObject.AddComponent<CanvasGroup>();
            bannerFade.blocksRaycasts = false;
            bannerTitle = Quill.Write(banner, Quill.Roman, 50, Quill.Rubric, TextAnchor.MiddleCenter, 20, 16, 900, 60);
            bannerText = Quill.Write(banner, Quill.Roman, 34, Quill.Ink, TextAnchor.MiddleCenter, 30, 72, 880, 100);
            bannerFade.alpha = 0;
            FitBanner();

            wishPlate = Quill.Fill(glade, new Color(0.12f, 0.07f, 0.04f, 0.55f), 0, 0, 1000, 46).gameObject;
            wishText = Quill.Write(wishPlate.transform, Quill.Italic, 30, Quill.Cream, TextAnchor.MiddleCenter, 10, 0, 980, 44);

            // The year on the left, sugar on the right.
            season = Quill.Write(Root, Quill.Roman, 42, Quill.Rubric, TextAnchor.MiddleLeft, 24, 8, 160, 50);
            yearName = Quill.Write(Root, Quill.Italic, 21, Quill.Ink, TextAnchor.MiddleLeft, 176, 8, 244, 54);
            yearName.resizeTextForBestFit = true;
            yearName.resizeTextMinSize = 16;
            yearName.resizeTextMaxSize = 21;
            BindTrack();
            pineLife = Quill.Write(Root, Quill.Roman, 22, Quill.Ink, TextAnchor.MiddleLeft, 24, 98, 236, 28);
            pineLife.horizontalOverflow = HorizontalWrapMode.Overflow;
            pineGauge = new Gauge(Root, Quill.Green, 262, 105, 154, 15);
            Quill.Picture(Root, "drop_gold", 438, 14, 50, 50);
            sugar = Quill.Write(Root, Quill.Roman, 48, Quill.Ink, TextAnchor.MiddleLeft, 496, 10, 210, 56);
            breath = Quill.Write(Root, Quill.Italic, 24, Quill.Ink, TextAnchor.MiddleLeft, 440, 68, 264, 32);
            breathGauge = new Gauge(Root, new Color32(0xD9, 0xA8, 0x3A, 255), 440, 107, 264, 11);

            // What was pressed last, right under the glade, where the hand that carries a card does not hide it.
            Quill.Picture(Root, "plate", 12, AboutY, 696, AboutH, 6);
            aboutTitle = Quill.Write(Root, Quill.Roman, 30, Quill.Rubric, TextAnchor.MiddleLeft, 26, AboutY + 4, 610, 36);
            aboutBadge = Quill.Picture(Root, "role_attack", 660, AboutY + 5, 38, 38);
            aboutText = Quill.Write(Root, Quill.Roman, 25, Quill.Ink, TextAnchor.UpperLeft, 26, AboutY + 40, 670, AboutH - 46);
            foreach (var t in new[] { aboutTitle, aboutText })
            {
                t.resizeTextForBestFit = true;
                t.resizeTextMinSize = 16;
                t.resizeTextMaxSize = t.fontSize;
                t.verticalOverflow = VerticalWrapMode.Truncate;
            }

            // The packets in a row, the desk where they wait, and the compost.
            for (int i = 0; i < Packet.All.Length; i++)
            {
                int k = i;
                float x = 14 + i * TileW;
                var tile = Quill.Picture(Root, "plate", x, PacketY, TileW - 5, PacketH, 6, true);
                packetArt[i] = Quill.Picture(tile.transform, "packet_" + i, 6, 5, TileW - 17, PacketH - 52);
                packetNames[i] = Quill.Write(tile.transform, Quill.Italic, 19, Quill.Ink, TextAnchor.MiddleCenter, 1, PacketH - 47, TileW - 7, 44);
                buy[i] = Quill.Button(tile.transform, 4, PacketH - 46, TileW - 13, 42, 26, () => PressPacket(k));
                tile.gameObject.AddComponent<Button>().onClick.AddListener(() => PressPacket(k));
            }
            desk = Quill.Picture(Root, "desk", DeskX, PacketY, DeskW, PacketH, 10).rectTransform;
            deskPacket = Quill.Picture(desk, "packet_0", 8, 5, DeskW - 16, PacketH - 10);
            deskHint = Rimmed(Quill.Write(desk, Quill.Italic, 22, Quill.Cream, TextAnchor.LowerCenter, 2, 8, DeskW - 4, PacketH - 16));
            deskCount = Rimmed(Quill.Write(desk, Quill.Roman, 34, Quill.Gold, TextAnchor.UpperRight, 8, 4, DeskW - 18, 40));
            Quill.Fill(desk, Color.clear, 0, 0, DeskW, PacketH, true).gameObject.AddComponent<Button>().onClick.AddListener(OpenAll);

            for (int i = 0; i < 3; i++) { int k = i; pace[i] = Quill.Button(Root, 14 + i * 66, ButtonY, 62, ButtonH, 26, () => { Folio.Game.Pace = k; Refresh(); }); }
            novice = Quill.Button(Root, 212, ButtonY, 176, ButtonH, 19, NextNovice);
            Quill.Button(Root, 392, ButtonY, 88, ButtonH, 20, ToHerbal).Label.text = "Herbal";
            sound = Quill.Button(Root, 484, ButtonY, 114, ButtonH, 18, () => { Folio.Mute(); Refresh(); });
            BindFeedback(Root, 602, ButtonY, 104, ButtonH, 19);

            // The hand. Its first three children lie below the cards.
            handBox = Quill.Box(Root, "Hand", 0, 0, Sheet.W, Sheet.H);
            handMark = Quill.Picture(handBox, "compost", HeapX + 4, PacketY, HeapW - 8, PacketH - 24, 0, true);
            handMark.gameObject.AddComponent<Touch>().Pressed = at => { if (chosen) { ToCompost(chosen); chosen = null; } };
            handNote = Quill.Write(handBox, Quill.Italic, 28, Quill.FadedInk, TextAnchor.MiddleCenter, 50, HandY, 620, CardView.H * CardS);
            handNote.transform.SetAsFirstSibling();
            compost = Quill.Write(handBox, Quill.Italic, 22, Quill.Ink, TextAnchor.MiddleCenter, HeapX, PacketY + PacketH - 26, HeapW, 26);
            over = new Flourish(Quill.Box(Root, "Over", 0, 0, Sheet.W, Sheet.H), Sheet.W);

            stayBox = Quill.Box(Root, "Stay", 0, 0, Sheet.W, Sheet.H);
            Quill.Write(stayBox, Quill.Roman, 38, Quill.Rubric, TextAnchor.MiddleCenter, 14, HandY - 14, 692, 46, "Which tree shall stand for ever?");
            stayWords = Quill.Write(stayBox, Quill.Roman, 25, Quill.Ink, TextAnchor.MiddleCenter, 24, HandY + 32, 672, 58);
            stayButton = Quill.Button(stayBox, 140, HandY + 94, 440, 66, 29, StayDone);
        }

        /// <summary>Buys a packet, or tells why it cannot be had yet.</summary>
        void PressPacket(int i)
        {
            told = -1;
            toldPacket = i;
            if (F.Open(i) && S.sugar >= F.Price(i) && !S.over) Buy(i);
            else { Folio.Sounds.Play("no"); Refresh(); }
        }
    }
}
