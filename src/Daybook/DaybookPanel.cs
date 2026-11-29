using System.Collections.Generic;
using System.Linq;
using SuperFantasyKingdom;
using SuperFantasyKingdom.UI;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace Daybook
{
    public sealed class DaybookPanel : MonoBehaviour
    {
        private sealed class Palette
        {
            internal Color32 Ink, Section, Rule, Stock, Quiet, Gold, Gain, Loss, NetCell, SavedBand, SavedRule, SavedTitle;
        }

        private static readonly Palette Default = new Palette
        {
            Ink = new Color32(39, 29, 23, 255),
            Section = new Color32(69, 48, 32, 255),
            Rule = new Color32(117, 83, 54, 255),
            Stock = new Color32(237, 225, 208, 255),
            Quiet = new Color32(175, 157, 141, 255),
            Gold = new Color32(255, 224, 158, 255),
            Gain = new Color32(177, 244, 152, 255),
            Loss = new Color32(255, 178, 155, 255),
            NetCell = new Color32(56, 40, 28, 255),
            SavedBand = new Color32(71, 44, 53, 255),
            SavedRule = new Color32(177, 115, 124, 255),
            SavedTitle = new Color32(255, 219, 206, 255)
        };

        private static readonly Palette HighContrast = new Palette
        {
            Ink = new Color32(17, 14, 12, 255),
            Section = new Color32(41, 29, 20, 255),
            Rule = new Color32(216, 166, 107, 255),
            Stock = new Color32(255, 255, 255, 255),
            Quiet = new Color32(228, 220, 210, 255),
            Gold = new Color32(255, 235, 164, 255),
            Gain = new Color32(196, 255, 148, 255),
            Loss = new Color32(255, 178, 150, 255),
            NetCell = new Color32(35, 24, 17, 255),
            SavedBand = new Color32(49, 24, 34, 255),
            SavedRule = new Color32(255, 157, 177, 255),
            SavedTitle = new Color32(255, 233, 227, 255)
        };

        private sealed class Row
        {
            internal LedgerEntry Entry;
            internal Text Title, Compact, Dawn, Earned, Spent, Now, Net;
            internal RectTransform NativeCounter, CompactDivider;
            internal int? LastDawn, LastNow;
            internal long LastEarned, LastSpent;
            internal bool Painted, ShowGross, Partial;
            internal bool HasDetails => !(Title is null);
        }

        private readonly List<Row> rows = new List<Row>();
        private UIResourceAmount[] nativeCounters;
        private RectTransform frame, strip, book, viewport;
        private Text fontSource, historyCaption, coverageNote;
        private float bookHeight;
        private bool hasKingdomCharters;
        private RectTransform charterBalance;
        private float nextCharterLookup;
        private int revision = -1;
        private DayRecord selected;
        private LedgerFilter filter;
        private bool highContrast;
        private Palette Colors => highContrast ? HighContrast : Default;
        private bool detailed, historyHintsVisible, noteVisible;
        private readonly LedgerTooltipLayout tooltipLayout = new LedgerTooltipLayout();

        private void OnEnable() => Canvas.willRenderCanvases += PlaceTooltip;

        private void OnDisable()
        {
            Canvas.willRenderCanvases -= PlaceTooltip;
            tooltipLayout.Restore();
        }

        private CanvasGroup visibility;
        private void PlaceTooltip()
        {
            if (frame == null || viewport == null || visibility == null) return;
            if (!detailed) AlignCompactValues();
            var overlays = OverlayManager.Instance;
            var obstructed = false;
            if (overlays != null && overlays.IsOpen())
            {
                var selection = overlays.GetOverlaySelection()?.parent as RectTransform;
                var tabs = overlays.GetOverlayTabsSelection() as RectTransform;
                obstructed = tooltipLayout.OverlapsVisible(frame, selection, viewport) ||
                    tooltipLayout.OverlapsVisible(frame, tabs, viewport);
            }
            float alpha = obstructed ? 0 : 1;
            if (visibility.alpha != alpha) visibility.alpha = alpha;
            tooltipLayout.Place(detailed && !obstructed ? frame : null, viewport);
        }
        private ButtonHint older, newer;

        private sealed class ButtonHint
        {
            internal RectTransform Root;
            internal Image Icon, Keycap;
            internal Text Key;
            internal Text Label;
            internal string Action, Verb;
        }

        internal static DaybookPanel Attach(UIHeader header)
        {
            var resources = header.transform.Find("PanelResources");
            var amount = resources?.Find("Wood/Amount")?.GetComponent<Text>();
            if (amount == null && resources != null) amount = resources.GetComponentInChildren<Text>(true);
            var border = resources?.GetComponent<Image>();
            if (amount == null || border == null)
                return null;

            var root = new GameObject("Daybook", typeof(RectTransform), typeof(LayoutElement));
            root.GetComponent<LayoutElement>().ignoreLayout = true;
            var panel = root.AddComponent<DaybookPanel>();
            panel.visibility = root.AddComponent<CanvasGroup>();
            panel.visibility.blocksRaycasts = false;
            panel.visibility.interactable = false;
            panel.fontSource = amount;
            panel.nativeCounters = HarmonyLib.AccessTools.Field(typeof(UIHeader), "mainResources")
                ?.GetValue(header) as UIResourceAmount[];
            panel.hasKingdomCharters = BepInEx.Bootstrap.Chainloader.PluginInfos.ContainsKey("gkj.sfk.kingdomcharters");
            panel.frame = (RectTransform)root.transform;
            panel.frame.SetParent(resources, false);
            panel.frame.anchorMin = Vector2.zero;
            panel.frame.anchorMax = Vector2.right;
            panel.frame.pivot = new Vector2(0.5f, 1);
            panel.frame.anchoredPosition = new Vector2(0, -4);
            var canvas = header.GetComponentInParent<Canvas>();
            if (canvas != null)
                panel.viewport = (RectTransform)canvas.rootCanvas.transform;

            var surface = root.AddComponent<Image>();
            surface.raycastTarget = false;
            surface.sprite = border.sprite;
            surface.type = border.type;
            surface.pixelsPerUnitMultiplier = border.pixelsPerUnitMultiplier;
            surface.color = border.color;
            panel.strip = panel.Inset("Daily changes");
            panel.book = panel.Inset("Daily ledger");
            return panel;
        }

        private RectTransform Inset(string name)
        {
            var image = GraphicChild<Image>(frame, name);
            var rect = image.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(5, 5);
            rect.offsetMax = new Vector2(-5, -5);
            return rect;
        }

        internal bool SelectRows(ResourceLedger ledger, DayRecord history, LedgerFilter nextFilter,
            bool useHighContrast, bool expanded, bool recording)
        {
            bool activityChanged = expanded && history == null && nextFilter.ActivityOnly && rows.Exists(row =>
                row.HasDetails != nextFilter.Includes(row.Entry.Group, row.Entry.Balance, recording));
            if (selected == history && revision == ledger.Revision && highContrast == useHighContrast &&
                filter.Groups == nextFilter.Groups && filter.ActivityOnly == nextFilter.ActivityOnly &&
                !activityChanged)
                return false;
            selected = history;
            revision = ledger.Revision;
            filter = nextFilter;
            highContrast = useHighContrast;
            strip.GetComponent<Image>().color = Colors.Ink;
            book.GetComponent<Image>().color = Colors.Ink;
            foreach (var container in new[] { strip, book })
                foreach (Transform child in container)
                {
                    child.gameObject.SetActive(false);
                    Destroy(child.gameObject);
                }
            rows.Clear();
            BuildRows(history == null ? ledger.Entries : ledger.HistoryRows(history),
                history == null ? ledger.HeaderCount : 0, recording);
            SetView(detailed, historyHintsVisible);
            return true;
        }

        private void BuildRows(List<LedgerEntry> entries, int headerCount, bool recording)
        {
            var colors = Colors;
            float y = 0;
            string group = null;
            // Discoveries and archived resources can follow their original sections.
            // GroupBy keeps the native material order at the front of the compact strip.
            var header = entries.Take(headerCount).ToList();
            entries = entries.GroupBy(entry => entry.Group).SelectMany(section => section).ToList();
            foreach (var entry in entries)
            {
                var row = new Row { Entry = entry };
                rows.Add(row);
                int counter = header.IndexOf(entry);
                if (counter >= 0)
                {
                    float left = (float)counter / headerCount;
                    float right = (float)(counter + 1) / headerCount;
                    if (counter > 0)
                        row.CompactDivider = Band(strip, "Material divider", left, left, 4, 18, colors.Rule, 0, -1)
                            .rectTransform;
                    row.Compact = Label(strip, "Net " + entry.Type, 26, TextAnchor.MiddleCenter);
                    Place(row.Compact.rectTransform, left, right, 0, 26);
                    if (nativeCounters != null && counter < nativeCounters.Length && nativeCounters[counter] != null)
                        row.NativeCounter = nativeCounters[counter].transform as RectTransform;
                }

                if (!filter.Includes(entry.Group, entry.Balance, recording)) continue;
                if (entry.Group != group)
                {
                    group = entry.Group;
                    // Group names are also stored in existing journals. Format only Daybook's own headings.
                    var titleText = group switch
                    {
                        "Food and supplies" => "Food and Supplies",
                        "Other stock" => "Other Stock",
                        "Archived stock" => "Archived Stock",
                        _ => group
                    };
                    var band = GraphicChild<Image>(book, "Section");
                    band.color = colors.Section;
                    Place(band.rectTransform, 0, 1, y, 26);
                    band.transform.SetAsFirstSibling();
                    var heading = Label(book, titleText, 24, TextAnchor.MiddleLeft);
                    Place(heading.rectTransform, 0, 0.33f, y, 26, 5, 2);
                    heading.color = colors.Gold;
                    y += 26;
                }

                Band(book, "Net cell", 0.88f, 1, y, 24, colors.NetCell);
                var icon = GraphicChild<Image>(book, entry.Type + " icon");
                icon.sprite = entry.Icon;
                icon.enabled = icon.sprite != null;
                icon.preserveAspect = true;
                Place(icon.rectTransform, 0, 0, y, 24, 3, -27);
                row.Title = Label(book, entry.Label, 23, TextAnchor.MiddleLeft);
                if (highContrast) row.Title.color = colors.Stock;
                Place(row.Title.rectTransform, 0, 0.33f, y, 24, 30, 2);
                row.Dawn = Number("Dawn", 0.33f, 0.46f, y);
                row.Dawn.color = colors.Stock;
                row.Earned = Number("Earned", 0.46f, 0.62f, y);
                row.Spent = Number("Spent", 0.62f, 0.76f, y);
                row.Now = Number("Now", 0.76f, 0.88f, y);
                row.Now.color = colors.Stock;
                row.Net = Number("Net", 0.88f, 1, y);
                y += 24;
            }
            if (y == 0)
            {
                var empty = Label(book, "No resources match the ledger filters.", 22, TextAnchor.MiddleCenter);
                empty.color = colors.Stock;
                Place(empty.rectTransform, 0, 1, 0, 32, 5, 5);
                y = 32;
            }
            else
            {
                ColumnTitle("Dawn", 0.33f, 0.46f);
                ColumnTitle("Earned", 0.46f, 0.62f, colors.Gain);
                ColumnTitle("Spent", 0.62f, 0.76f, colors.Loss);
                ColumnTitle(selected == null ? "Now" : "Last", 0.76f, 0.88f);
                ColumnTitle("Net", 0.88f, 1);
            }
            Band(book, "Selected day", 0, 1, y, 26, selected == null ? colors.Section : colors.SavedBand);
            Band(book, "Selected day rule", 0, 1, y, 2, selected == null ? colors.Rule : colors.SavedRule);
            historyCaption = Label(book, "", 23, TextAnchor.MiddleCenter);
            historyCaption.color = selected == null ? colors.Gold : colors.SavedTitle;
            Place(historyCaption.rectTransform, 0, 1, y, 26);
            coverageNote = Label(book, "* Counts start at first observation and exclude gaps.", 20, TextAnchor.MiddleCenter);
            coverageNote.color = colors.Gold;
            bookHeight = y + 36;
            older = MakeHint(book, ControllerLedger.Older, "Older", 0, 0.5f, y + 26);
            newer = MakeHint(book, ControllerLedger.Newer, "Newer", 0.5f, 1, y + 26);
        }

        private ButtonHint MakeHint(RectTransform parent, string action, string verb,
            float left, float right, float top)
        {
            var root = (RectTransform)new GameObject(verb, typeof(RectTransform)).transform;
            root.SetParent(parent, false);
            Place(root, left, right, top, 26);
            var icon = GraphicChild<Image>(root, "Button");
            icon.preserveAspect = true;
            var keycap = Band(root, "Keycap", 0, 0, 3, 20, Colors.Section, 0, -52);
            var key = Label(keycap.rectTransform, "", 19, TextAnchor.MiddleCenter);
            key.color = Colors.Gold;
            Place(key.rectTransform, 0, 1, 0, 20, 2, 2);
            var label = Label(root, verb, 21, TextAnchor.MiddleLeft);
            if (highContrast) label.color = Colors.Stock;
            return new ButtonHint { Root = root, Icon = icon, Keycap = keycap, Key = key,
                Label = label, Action = action, Verb = verb };
        }

        internal void UpdatePagingHints(PlayerInput player, bool canGoOlder, bool canGoNewer)
        {
            ShowHint(older, player, "PgUp", canGoOlder);
            ShowHint(newer, player, "PgDn", canGoNewer);
        }

        private static void ShowHint(ButtonHint hint, PlayerInput player, string keyboardKey, bool available)
        {
            string binding = "";
            Sprite sprite = null;
            if (available)
            {
                if (player == null) binding = keyboardKey;
                else sprite = ControllerLedger.Glyph(player, hint.Action, out binding);
            }
            bool visible = sprite != null || !string.IsNullOrEmpty(binding);
            hint.Root.gameObject.SetActive(visible);
            if (!visible) return;
            hint.Icon.sprite = sprite;
            hint.Icon.enabled = sprite != null;
            bool keyboard = sprite == null && player == null;
            hint.Keycap.gameObject.SetActive(keyboard);
            if (keyboard) hint.Key.text = binding;
            hint.Label.text = sprite != null || keyboard ? hint.Verb : binding + "  " + hint.Verb;

            float promptWidth = sprite != null ? 26 : keyboard ? 52 : 0;
            float labelOffset = promptWidth > 0 ? promptWidth + 4 : 0;
            float labelWidth = Mathf.Min(Mathf.Ceil(hint.Label.preferredWidth) + 2,
                Mathf.Max(0, hint.Root.rect.width - labelOffset - 12));
            // Center each complete shortcut in its half, including the binding and its label.
            float left = -(labelOffset + labelWidth) / 2;
            if (sprite != null)
                Place(hint.Icon.rectTransform, 0.5f, 0.5f, 1, 24, left, -left - promptWidth);
            else if (keyboard)
                Place(hint.Keycap.rectTransform, 0.5f, 0.5f, 3, 20, left, -left - promptWidth);
            Place(hint.Label.rectTransform, 0.5f, 0.5f, 0, 26, left + labelOffset, left);
        }

        private void ColumnTitle(string title, float left, float right, Color32? accent = null)
        {
            var label = Label(book, title, 23, TextAnchor.MiddleRight);
            Place(label.rectTransform, left, right, 0, 26, 1, 5);
            label.color = accent ?? Colors.Gold;
        }

        private void AlignCompactValues()
        {
            foreach (var row in rows)
            {
                var counter = row.NativeCounter;
                if (counter == null || !counter.gameObject.activeInHierarchy) continue;

                // Align to the live HUD slots after Unity's layout pass, including at large UI scale.
                var bounds = counter.rect;
                float left = strip.InverseTransformPoint(counter.TransformPoint(new Vector3(bounds.xMin, 0))).x
                    - strip.rect.xMin;
                float right = strip.InverseTransformPoint(counter.TransformPoint(new Vector3(bounds.xMax, 0))).x
                    - strip.rect.xMin;
                var label = row.Compact.rectTransform;
                if (right <= left || (label.anchorMax.x == 0 &&
                    Mathf.Approximately(label.offsetMin.x, left) &&
                    Mathf.Approximately(label.offsetMax.x, right)))
                    continue;

                Place(label, 0, 0, 0, 26, left, -right);
                if (row.CompactDivider != null)
                    Place(row.CompactDivider, 0, 0, 4, 18, left - 2, 1 - left);
            }
        }

        private Text Number(string name, float left, float right, float y)
        {
            var label = Label(book, name, 24, TextAnchor.MiddleRight);
            Place(label.rectTransform, left, right, y, 24, 1, 5);
            return label;
        }

        internal bool SyncView(bool expanded, bool showHistoryHints, bool recording)
        {
            bool showNote = expanded && recording && rows.Exists(row => row.HasDetails && row.Entry.Balance.IsPartial);
            bool changed = expanded != detailed || historyHintsVisible != showHistoryHints || showNote != noteVisible;
            noteVisible = showNote;
            if (changed)
                SetView(expanded, showHistoryHints);
            if (expanded && viewport != null)
            {
                // Fit the expanded ledger on shorter windows in the same pixel space as the HUD.
                Vector2 topRight = viewport.InverseTransformPoint(frame.position);
                float unit = Mathf.Abs(viewport.InverseTransformVector(frame.parent.TransformVector(Vector3.up)).y);
                float room = topRight.y - AvailableBottom(topRight.x, unit) - 8;
                if (room > 0 && unit > 0)
                    frame.localScale = Vector3.one * Mathf.Min(1, room / (frame.sizeDelta.y * unit));
            }
            return changed;
        }

        private float AvailableBottom(float right, float unit)
        {
            float bottom = viewport.rect.yMin;
            if (!hasKingdomCharters) return bottom;
            // The optional badge is created when a supply charter first incurs debt.
            if (charterBalance == null && Time.unscaledTime >= nextCharterLookup)
            {
                nextCharterLookup = Time.unscaledTime + 0.25f;
                charterBalance = GameObject.Find("/Kingdom Charters debt/Balance")?.transform as RectTransform;
            }
            if (charterBalance == null || !charterBalance.gameObject.activeInHierarchy) return bottom;
            Rect badge = tooltipLayout.Bounds(charterBalance, viewport);
            return right > badge.xMin && right - frame.rect.width * unit < badge.xMax
                ? Mathf.Max(bottom, badge.yMax) : bottom;
        }

        private void SetView(bool expanded, bool showHistoryHints)
        {
            detailed = expanded;
            historyHintsVisible = showHistoryHints;
            older.Root.gameObject.SetActive(showHistoryHints);
            newer.Root.gameObject.SetActive(showHistoryHints);
            strip.gameObject.SetActive(!expanded);
            book.gameObject.SetActive(expanded);
            coverageNote.gameObject.SetActive(noteVisible);
            float controlsHeight = showHistoryHints ? 26 : 0;
            Place(coverageNote.rectTransform, 0, 1, bookHeight - 10 + controlsHeight, 24, 5, 5);
            frame.localScale = Vector3.one;
            frame.pivot = new Vector2(1, 1);
            frame.sizeDelta = new Vector2(expanded ? 140 : 0, expanded ? bookHeight + controlsHeight + (noteVisible ? 24 : 0) : 36);
            frame.anchoredPosition = new Vector2(0, -4);
        }

        internal void Refresh(string caption, bool recording)
        {
            historyCaption.text = caption;
            var colors = Colors;
            foreach (var row in rows)
            {
                bool hasDetails = row.HasDetails;
                if (!hasDetails && row.Compact is null) continue;
                var entry = row.Entry.Balance;
                bool showGross = recording && entry.HasSample;
                bool partial = showGross && entry.IsPartial;
                if (row.Painted && row.ShowGross == showGross && row.Partial == partial && row.LastDawn == entry.Dawn && row.LastNow == entry.Now &&
                    row.LastEarned == entry.Earned && row.LastSpent == entry.Spent)
                    continue;
                if (hasDetails && (!row.Painted || row.Partial != partial))
                    row.Title.text = partial ? row.Entry.Label + "*" : row.Entry.Label;
                row.Painted = true;
                row.ShowGross = showGross;
                row.Partial = partial;
                row.LastDawn = entry.Dawn;
                row.LastNow = entry.Now;
                row.LastEarned = entry.Earned;
                row.LastSpent = entry.Spent;
                long? net = (long?)entry.Now - entry.Dawn;
                string delta = net?.ToString("+0;-0;0") ?? "–";
                Color32 color = net > 0 ? colors.Gain : net < 0 ? colors.Loss : colors.Quiet;
                if (hasDetails)
                {
                    row.Earned.text = showGross ? entry.Earned.ToString() : "\u2013";
                    row.Spent.text = showGross ? entry.Spent.ToString() : "\u2013";
                    row.Earned.color = showGross && entry.Earned > 0 ? colors.Gain : colors.Quiet;
                    row.Spent.color = showGross && entry.Spent > 0 ? colors.Loss : colors.Quiet;
                    row.Dawn.text = entry.Dawn?.ToString() ?? "–";
                    row.Now.text = entry.Now?.ToString() ?? "–";
                    row.Net.text = delta;
                    row.Net.color = color;
                }
                if (!(row.Compact is null))
                {
                    row.Compact.text = delta;
                    row.Compact.color = color;
                }
            }
        }

        private static T GraphicChild<T>(RectTransform parent, string name) where T : Graphic
        {
            var child = new GameObject(name, typeof(RectTransform));
            child.transform.SetParent(parent, false);
            var graphic = child.AddComponent<T>();
            graphic.raycastTarget = false;
            return graphic;
        }

        private static Image Band(RectTransform parent, string name, float left, float right,
            float top, float height, Color32 color, float insetLeft = 0, float insetRight = 0)
        {
            var band = GraphicChild<Image>(parent, name);
            band.color = color;
            Place(band.rectTransform, left, right, top, height, insetLeft, insetRight);
            return band;
        }

        private Text Label(RectTransform parent, string text, int size, TextAnchor alignment)
        {
            var label = GraphicChild<Text>(parent, text);
            label.font = fontSource.font;
            label.fontStyle = fontSource.fontStyle;
            label.fontSize = label.resizeTextMaxSize = size;
            label.resizeTextMinSize = 12;
            label.resizeTextForBestFit = true;
            label.alignment = alignment;
            label.supportRichText = false;
            label.text = text;
            return label;
        }

        private static void Place(RectTransform rect, float left, float right, float top,
            float height, float insetLeft = 0, float insetRight = 0)
        {
            rect.anchorMin = new Vector2(left, 1);
            rect.anchorMax = new Vector2(right, 1);
            rect.offsetMin = new Vector2(insetLeft, -top - height);
            rect.offsetMax = new Vector2(-insetRight, -top);
        }
    }
}
