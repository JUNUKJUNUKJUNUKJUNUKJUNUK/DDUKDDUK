using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;

namespace TteokBangatgan.Phone.EditorTools
{
    /// <summary>
    /// 작가가 쓴 .docx 대본을 soeun_stories.json의 StoryData 형식으로 바꾼다.
    /// 변환 규칙과 한계: Assets/PhonePrototype/Docs/SCRIPT_CONVERTER.md
    /// 이 클래스는 UnityEditor에 기대지 않는다(창은 ScriptDocxConverterWindow).
    /// </summary>
    public static class ScriptDocxConverter
    {
        public enum Kind { Title, Subtitle, Heading1, Heading2, Note, Label, Cue, Dialogue, Action, Branch, Plain }

        public sealed class Paragraph
        {
            public Kind kind;
            public string text;
            public override string ToString() => $"[{kind}] {text}";
        }

        public sealed class Result
        {
            public readonly List<StoryData> stories = new List<StoryData>();
            public readonly List<string> warnings = new List<string>();
        }

        const string Circled = "①②③④⑤⑥⑦⑧⑨";
        const string WordNs = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";

        static readonly Regex DialogueLine = new Regex(
            @"^(?<sp>[가-힣A-Za-z0-9]{1,8}(?:\s?·\s?문자|\s메시지)?)(?:\s{2,}|\t+|(?=[“""「]))(?<tx>\S.*)$");
        static readonly Regex SceneHeading = new Regex(@"^(?:장면|씬)\s*\d+\s*(?<rest>.*)$");
        static readonly Regex NumberedHeading = new Regex(@"^\S+\s+(?<n>\d+)(?:\s|$)");
        static readonly Regex BranchMarker = new Regex(@"^선택\s*(?<g>\d+)\s*(?<l>[A-Za-z])(?:\s+(?<label>.*))?$");
        static readonly Regex CueOnly = new Regex(@"^(?:\s*\[[^\[\]]*\])+\s*$");
        static readonly Regex CuePart = new Regex(@"\[(?<c>[^\[\]]*)\]");
        static readonly Regex ActionPrefix = new Regex(@"^(?:행동\s*·\s*표정|행동 및 표정)\s{2,}");

        // ───────────────────────────── docx 읽기 ─────────────────────────────

        /// <summary>docx 본문 문단을 순서대로 읽는다. 문단 안의 줄바꿈(w:br)은 별도 문단으로 나눈다.</summary>
        public static List<Paragraph> ReadParagraphs(string docxPath)
        {
            var styles = new Dictionary<string, string>();
            XmlDocument document;
            using (var zip = ZipFile.OpenRead(docxPath))
            {
                var styleEntry = zip.GetEntry("word/styles.xml");
                if (styleEntry != null)
                {
                    var styleXml = LoadXml(styleEntry);
                    var ns = Namespaces(styleXml);
                    foreach (XmlElement style in styleXml.SelectNodes("//w:style", ns))
                    {
                        var id = style.GetAttribute("styleId", WordNs);
                        var name = (style.SelectSingleNode("w:name", ns) as XmlElement)?.GetAttribute("val", WordNs);
                        if (!string.IsNullOrEmpty(id)) styles[id] = (name ?? id).ToLowerInvariant();
                    }
                }
                var entry = zip.GetEntry("word/document.xml") ?? throw new InvalidDataException("word/document.xml이 없습니다.");
                document = LoadXml(entry);
            }

            var nsm = Namespaces(document);
            var result = new List<Paragraph>();
            foreach (XmlElement p in document.SelectNodes("//w:body//w:p", nsm))
            {
                var styleId = (p.SelectSingleNode("w:pPr/w:pStyle", nsm) as XmlElement)?.GetAttribute("val", WordNs) ?? "";
                styles.TryGetValue(styleId, out var styleName);
                var kind = KindOf(styleName ?? "");
                var text = new StringBuilder();
                foreach (XmlNode node in p.SelectNodes(".//w:t|.//w:tab|.//w:br|.//w:cr", nsm))
                {
                    // 문단 속성(w:pPr) 안의 탭 정의는 글자가 아니다.
                    if (node.LocalName == "tab" && node.ParentNode?.LocalName == "tabs") continue;
                    text.Append(node.LocalName == "t" ? node.InnerText : node.LocalName == "tab" ? "\t" : "\n");
                }
                foreach (var line in text.ToString().Split('\n'))
                    result.Add(new Paragraph { kind = kind, text = line.Replace(' ', ' ').Trim() });
            }
            return result;
        }

        static XmlDocument LoadXml(ZipArchiveEntry entry)
        {
            var xml = new XmlDocument();
            using (var stream = entry.Open()) xml.Load(stream);
            return xml;
        }

        static XmlNamespaceManager Namespaces(XmlDocument xml)
        {
            var ns = new XmlNamespaceManager(xml.NameTable);
            ns.AddNamespace("w", WordNs);
            return ns;
        }

        static Kind KindOf(string style)
        {
            if (style == "title") return Kind.Title;
            if (style == "subtitle") return Kind.Subtitle;
            if (style == "heading 1") return Kind.Heading1;
            if (style.StartsWith("heading ")) return Kind.Heading2;
            if (style.Contains("note")) return Kind.Note;
            if (style.Contains("label")) return Kind.Label;
            if (style.Contains("cue")) return Kind.Cue;
            if (style.Contains("dialogue")) return Kind.Dialogue;
            if (style.Contains("action") || style.Contains("stage direction")) return Kind.Action;
            if (style.Contains("branch")) return Kind.Branch;
            return Kind.Plain;
        }

        // ───────────────────────────── 변환 ─────────────────────────────

        /// <param name="activityIds">문서 안 이야기(제목 문단) 순서대로 붙일 activityId. 모자라면 story_2처럼 만든다.</param>
        /// <param name="isKnownLocation">장소 이름인지 판단(기본: SceneArtwork.KeyFor가 아는 이름).</param>
        public static Result Convert(IList<Paragraph> paragraphs, IList<string> activityIds, Func<string, bool> isKnownLocation = null)
        {
            isKnownLocation ??= name => SceneArtwork.KeyFor(name) != null;
            var result = new Result();
            var builder = new Builder(result, activityIds, isKnownLocation);
            var items = paragraphs.Where(p => !string.IsNullOrEmpty(p.text)).ToList();
            bool hasTitleStyle = items.Any(p => p.kind == Kind.Title);
            if (!hasTitleStyle && items.Count > 0) items[0] = new Paragraph { kind = Kind.Title, text = items[0].text };
            for (int i = 0; i < items.Count; i++) builder.Feed(items, i);
            builder.Finish();
            return result;
        }

        sealed class Builder
        {
            readonly Result result;
            readonly IList<string> activityIds;
            readonly Func<string, bool> known;

            StoryData story;
            readonly HashSet<StoryNode> headingNodes = new HashSet<StoryNode>();
            string location, branch = "", pendingPrompt, savedLocation;
            bool phone, savedPhone;
            enum Mode { None, Circled, Lettered }
            Mode mode;
            int optionCount, letterGroup;

            public Builder(Result result, IList<string> activityIds, Func<string, bool> known)
            {
                this.result = result;
                this.activityIds = activityIds ?? Array.Empty<string>();
                this.known = known;
            }

            public void Feed(List<Paragraph> items, int index)
            {
                var p = items[index];
                var text = p.text;
                switch (p.kind)
                {
                    case Kind.Title: StartStory(text); return;
                    case Kind.Subtitle: case Kind.Note: case Kind.Label: return;
                }
                if (story == null) StartStory("");

                var marker = BranchMarker.Match(text);
                if (p.kind == Kind.Branch || marker.Success)
                {
                    if (marker.Success) EnterLetteredBranch(items, index, marker);
                    else result.warnings.Add($"[{story.activityId}] 분기 표시를 읽지 못함: {text}");
                    return;
                }

                if (p.kind == Kind.Heading1 || p.kind == Kind.Heading2)
                {
                    Heading(items, index, p.kind);
                    return;
                }

                if (p.kind == Kind.Cue || CueOnly.IsMatch(text))
                {
                    var parts = CuePart.Matches(text).Cast<Match>().Select(m => m.Groups["c"].Value.Trim()).ToList();
                    if (parts.Count == 0) parts.Add(text.Trim('[', ']', ' '));
                    for (int k = 0; k < parts.Count; k++)
                    {
                        var part = parts[k];
                        if (part.Length == 0) continue;
                        bool last = k == parts.Count - 1;
                        if (last && part.Contains("선택") && NextText(items, index)?.Contains("①") == true)
                        {
                            pendingPrompt = part;
                            continue;
                        }
                        Cue(part);
                    }
                    return;
                }

                if (text.IndexOf('①') >= 0)
                {
                    CircledChoice(text);
                    return;
                }

                var body = ActionPrefix.Replace(text, "");
                var line = p.kind == Kind.Action ? Match.Empty : DialogueLine.Match(body);
                if (line.Success)
                {
                    var speaker = line.Groups["sp"].Value.Trim();
                    var node = Add("dialogue", line.Groups["tx"].Value.Trim());
                    node.speaker = speaker;
                    if (IsMessage(speaker)) node.phone = true;
                    return;
                }
                if (p.kind == Kind.Dialogue)
                    result.warnings.Add($"[{story.activityId}] 대사 문단인데 화자를 찾지 못해 지문으로 넣음: {text}");
                Add("narration", body);
            }

            void StartStory(string title)
            {
                Finish();
                int n = result.stories.Count;
                var id = n < activityIds.Count && !string.IsNullOrWhiteSpace(activityIds[n])
                    ? activityIds[n].Trim() : "story_" + (n + 1);
                story = new StoryData { id = id, activityId = id, title = title };
                result.stories.Add(story);
                location = null;
                branch = "";
                pendingPrompt = savedLocation = null;
                phone = false;
                mode = Mode.None;
                headingNodes.Clear();
            }

            void Heading(List<Paragraph> items, int index, Kind kind)
            {
                var text = items[index].text;
                // 바로 뒤가 "선택1 A" 같은 분기 표시면 이 제목은 선택지의 질문 자리다.
                if (BranchMarker.IsMatch(NextScriptText(items, index) ?? ""))
                {
                    pendingPrompt = text;
                    return;
                }
                if (mode == Mode.Lettered)
                {
                    // "공통 진행" 같은 제목: 분기가 끝나고 공통 흐름으로 돌아온다. 제목 자체는 넣지 않는다.
                    mode = Mode.None;
                    branch = "";
                    if (savedLocation != null) location = savedLocation;
                    return;
                }
                if (mode == Mode.Circled)
                {
                    var numbered = NumberedHeading.Match(text);
                    int n = numbered.Success ? int.Parse(numbered.Groups["n"].Value, CultureInfo.InvariantCulture) : 0;
                    if (n >= 1 && n <= optionCount && n <= Circled.Length && (kind == Kind.Heading1 || branch == ""))
                    {
                        branch = Circled[n - 1].ToString();
                        location = savedLocation;
                        phone = savedPhone;
                    }
                    else if (kind == Kind.Heading1)
                    {
                        mode = Mode.None;
                        branch = "";
                    }
                }

                var scene = SceneHeading.Match(text);
                var label = scene.Success ? scene.Groups["rest"].Value.Trim() : text;
                var found = FindLocation(label);
                if (found != null) location = found;
                var node = Add("stage", scene.Success ? found ?? label : text);
                headingNodes.Add(node);
            }

            void Cue(string part)
            {
                foreach (var segment in part.Split('/').Select(s => s.Trim()))
                {
                    string value = null;
                    if (segment.StartsWith("배경 전환:", StringComparison.Ordinal)) value = segment.Substring("배경 전환:".Length);
                    else if (segment.StartsWith("배경:", StringComparison.Ordinal)) value = segment.Substring("배경:".Length);
                    if (value != null) location = FindLocation(value.Trim()) ?? value.Trim();
                }
                bool closes = part.Contains("휴대폰 화면 닫힘");
                bool opens = !closes && (part.Contains("휴대폰 화면") || part.Contains("대화 상대:"));
                if (opens) phone = true;
                var node = Add("stage", part);
                if (closes) { phone = false; node.phone = false; }
            }

            void CircledChoice(string text)
            {
                var node = Add("choice", pendingPrompt ?? "선택");
                pendingPrompt = null;
                foreach (Match m in Regex.Matches(text, "([" + Circled + "])([^" + Circled + "]*)"))
                    node.options.Add(new StoryOption { branch = m.Groups[1].Value, text = Unquote(m.Groups[2].Value) });
                mode = Mode.Circled;
                optionCount = node.options.Count;
                savedLocation = location;
                savedPhone = phone;
            }

            void EnterLetteredBranch(List<Paragraph> items, int index, Match marker)
            {
                int group = int.Parse(marker.Groups["g"].Value, CultureInfo.InvariantCulture);
                if (mode != Mode.Lettered || letterGroup != group)
                {
                    var node = Add("choice", pendingPrompt ?? "선택");
                    pendingPrompt = null;
                    for (int i = index; i < items.Count && items[i].kind != Kind.Title; i++)
                    {
                        var m = BranchMarker.Match(items[i].text);
                        if (!m.Success || m.Groups["g"].Value != marker.Groups["g"].Value) continue;
                        var label = m.Groups["label"].Value.Trim();
                        if (label.Length == 0) label = FirstLineAfter(items, i);
                        node.options.Add(new StoryOption { branch = group + m.Groups["l"].Value.ToUpperInvariant(), text = label });
                    }
                    mode = Mode.Lettered;
                    letterGroup = group;
                    savedLocation = location;
                    savedPhone = phone;
                }
                branch = group + marker.Groups["l"].Value.ToUpperInvariant();
                location = savedLocation;
                phone = savedPhone;
            }

            /// <summary>분기 표시에 설명이 없을 때: 그 분기의 첫 대사(따옴표 제외)를 선택지 문구로 쓴다.</summary>
            static string FirstLineAfter(List<Paragraph> items, int index)
            {
                for (int i = index + 1; i < items.Count; i++)
                {
                    var p = items[i];
                    if (p.kind == Kind.Label || p.kind == Kind.Note) continue;
                    var m = DialogueLine.Match(p.text);
                    if (m.Success) return Unquote(m.Groups["tx"].Value);
                    break;
                }
                return items[index].text;
            }

            StoryNode Add(string type, string text)
            {
                var node = new StoryNode { type = type, text = text, branch = branch, location = location, phone = phone };
                story.nodes.Add(node);
                return node;
            }

            string FindLocation(string text)
            {
                if (string.IsNullOrEmpty(text)) return null;
                if (known(text)) return text;
                // 단어를 이어 붙인 모든 구간 중 아는 장소 이름을 찾는다. 뒤에 나오는 것, 같으면 긴 것을 고른다.
                var words = text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                string best = null;
                int bestEnd = -1, bestLength = 0;
                for (int s = 0; s < words.Length; s++)
                    for (int e = s; e < words.Length; e++)
                    {
                        var candidate = string.Join(" ", words, s, e - s + 1);
                        if (!known(candidate)) continue;
                        if (e > bestEnd || e == bestEnd && candidate.Length > bestLength)
                        {
                            best = candidate;
                            bestEnd = e;
                            bestLength = candidate.Length;
                        }
                    }
                return best;
            }

            public void Finish()
            {
                if (story == null) return;
                var nodes = story.nodes;
                // 내용 없이 끝나는 제목(예: "반복 이벤트 처리" 아래 메모만 있는 절)은 뺀다.
                for (int i = nodes.Count - 1; i >= 0; i--)
                    if (headingNodes.Contains(nodes[i]) && (i == nodes.Count - 1 || headingNodes.Contains(nodes[i + 1])))
                        nodes.RemoveAt(i);
                // 앞쪽 장소가 비어 있으면 처음 나온 장소로 채운다.
                var first = nodes.FirstOrDefault(n => !string.IsNullOrEmpty(n.location))?.location ?? "";
                foreach (var node in nodes)
                {
                    if (string.IsNullOrEmpty(node.location)) node.location = first;
                    else break;
                }
                foreach (var node in nodes) node.location ??= first;
                // 문자 두 줄 사이에 끼인 지문은 휴대폰 대화 화면 안에 함께 보여 준다.
                for (int i = 0; i < nodes.Count; i++)
                {
                    if (nodes[i].type != "narration" || nodes[i].phone) continue;
                    var before = Neighbor(nodes, i, -1);
                    var after = Neighbor(nodes, i, +1);
                    if (before != null && after != null && IsMessage(before.speaker) && IsMessage(after.speaker))
                        nodes[i].phone = true;
                }
                for (int i = 0; i < nodes.Count; i++) nodes[i].id = story.activityId + "_" + i.ToString("000");
                story = null;
            }

            static StoryNode Neighbor(List<StoryNode> nodes, int index, int step)
            {
                var branch = nodes[index].branch;
                for (int i = index + step; i >= 0 && i < nodes.Count; i += step)
                {
                    var node = nodes[i];
                    if (node.branch != branch && !string.IsNullOrEmpty(node.branch)) continue;
                    if (node.type == "dialogue") return node;
                    if (node.type != "narration") return null;
                }
                return null;
            }

            static string NextText(List<Paragraph> items, int index) =>
                index + 1 < items.Count ? items[index + 1].text : null;

            static string NextScriptText(List<Paragraph> items, int index)
            {
                for (int i = index + 1; i < items.Count; i++)
                    if (items[i].kind != Kind.Label && items[i].kind != Kind.Note) return items[i].text;
                return null;
            }
        }

        static bool IsMessage(string speaker) =>
            speaker != null && (speaker.Contains("문자") || speaker.Contains("메시지"));

        static string Unquote(string value)
        {
            value = value.Trim();
            if (value.Length >= 2 && "“\"「".IndexOf(value[0]) >= 0 && "”\"」".IndexOf(value[value.Length - 1]) >= 0)
                value = value.Substring(1, value.Length - 2).Trim();
            return value;
        }

        // ───────────────────────────── JSON 쓰기 ─────────────────────────────

        /// <summary>soeun_stories.json과 같은 모양({"stories":[...]})으로 쓴다. 빈 값은 생략한다.</summary>
        public static string ToJson(IEnumerable<StoryData> stories)
        {
            var sb = new StringBuilder();
            sb.Append("{\n  \"stories\": [");
            bool firstStory = true;
            foreach (var s in stories)
            {
                sb.Append(firstStory ? "\n" : ",\n");
                firstStory = false;
                sb.Append("    {\n");
                Field(sb, 6, "id", s.id, false);
                Field(sb, 6, "activityId", s.activityId, false);
                Field(sb, 6, "title", s.title ?? "", false);
                sb.Append("      \"nodes\": [");
                for (int i = 0; i < s.nodes.Count; i++)
                {
                    var n = s.nodes[i];
                    sb.Append(i == 0 ? "\n" : ",\n").Append("        {\n");
                    var fields = new List<string>
                    {
                        Pair("id", n.id), Pair("type", n.type), Pair("text", n.text ?? ""),
                        Pair("branch", n.branch ?? ""), Pair("location", n.location ?? "")
                    };
                    if (!string.IsNullOrEmpty(n.speaker)) fields.Add(Pair("speaker", n.speaker));
                    if (n.phone) fields.Add("\"phone\": true");
                    if (n.options.Count > 0)
                        fields.Add("\"options\": [" + string.Join(", ", n.options.Select(o =>
                            "{ " + Pair("text", o.text) + ", " + Pair("branch", o.branch) + " }")) + "]");
                    sb.Append(string.Join(",\n", fields.Select(f => "          " + f))).Append("\n        }");
                }
                sb.Append("\n      ]\n    }");
            }
            sb.Append("\n  ]\n}\n");
            return sb.ToString();
        }

        static void Field(StringBuilder sb, int indent, string name, string value, bool last) =>
            sb.Append(' ', indent).Append(Pair(name, value)).Append(last ? "\n" : ",\n");

        static string Pair(string name, string value) => "\"" + name + "\": " + Quote(value);

        static string Quote(string value)
        {
            var sb = new StringBuilder("\"");
            foreach (var c in value ?? "")
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4"));
                        else sb.Append(c);
                        break;
                }
            }
            return sb.Append('"').ToString();
        }

        // ───────────────────────────── 기존 JSON과 비교 ─────────────────────────────

        /// <summary>
        /// 변환 결과와 기존 이야기를 줄 단위로 맞춰 본다(종류·화자·본문·분기가 같은 줄을 순서대로 짝지음).
        /// 짝지어진 줄은 장소·휴대폰 표시까지 비교하고, 짝이 없는 줄은 양쪽 목록으로 보여 준다.
        /// </summary>
        public static string Compare(StoryData converted, StoryData existing)
        {
            var report = new StringBuilder();
            report.AppendLine($"== {converted.activityId}: 변환 {converted.nodes.Count}줄 / 기존 {existing.nodes.Count}줄");
            report.AppendLine($"   제목: 변환 \"{converted.title}\" / 기존 \"{existing.title}\"");
            report.AppendLine("   종류별 줄 수(변환/기존): " + string.Join(", ",
                new[] { "stage", "narration", "dialogue", "choice" }.Select(t =>
                    $"{t} {converted.nodes.Count(n => n.type == t)}/{existing.nodes.Count(n => n.type == t)}")));

            var a = converted.nodes;
            var b = existing.nodes;
            var lcs = new int[a.Count + 1, b.Count + 1];
            for (int i = a.Count - 1; i >= 0; i--)
                for (int j = b.Count - 1; j >= 0; j--)
                    lcs[i, j] = Key(a[i]) == Key(b[j]) ? lcs[i + 1, j + 1] + 1 : Math.Max(lcs[i + 1, j], lcs[i, j + 1]);

            var onlyConverted = new List<string>();
            var onlyExisting = new List<string>();
            var fieldDiffs = new List<string>();
            int matched = 0, optionMatched = 0, choices = 0;
            for (int i = 0, j = 0; i < a.Count || j < b.Count;)
            {
                if (i < a.Count && j < b.Count && Key(a[i]) == Key(b[j]))
                {
                    matched++;
                    if (a[i].type == "choice")
                    {
                        choices++;
                        if (Options(a[i]) == Options(b[j])) optionMatched++;
                        else fieldDiffs.Add($"   선택지 {a[i].id}: 변환 [{Options(a[i])}] / 기존 [{Options(b[j])}]");
                    }
                    if ((a[i].location ?? "") != (b[j].location ?? ""))
                        fieldDiffs.Add($"   장소 {a[i].id}↔{b[j].id}: \"{a[i].location}\" / \"{b[j].location}\"  | {Short(a[i].text)}");
                    if (a[i].phone != b[j].phone)
                        fieldDiffs.Add($"   휴대폰 {a[i].id}↔{b[j].id}: {a[i].phone} / {b[j].phone}  | {Short(a[i].text)}");
                    i++; j++;
                }
                else if (j >= b.Count || i < a.Count && lcs[i + 1, j] >= lcs[i, j + 1])
                {
                    onlyConverted.Add($"   + {a[i].id} [{a[i].type}] {a[i].speaker} {Branch(a[i])}| {Short(a[i].text)}");
                    i++;
                }
                else
                {
                    onlyExisting.Add($"   - {b[j].id} [{b[j].type}] {b[j].speaker} {Branch(b[j])}| {Short(b[j].text)}");
                    j++;
                }
            }

            report.AppendLine($"   종류·화자·본문·분기 일치: {matched}줄 (변환의 {Percent(matched, a.Count)}, 기존의 {Percent(matched, b.Count)})");
            if (choices > 0) report.AppendLine($"   일치한 선택지 {choices}개 중 문구·분기까지 같은 것 {optionMatched}개");
            int locationDiffs = fieldDiffs.Count(d => d.StartsWith("   장소"));
            int phoneDiffs = fieldDiffs.Count(d => d.StartsWith("   휴대폰"));
            report.AppendLine($"   일치한 줄 중 장소가 다른 줄 {locationDiffs}개, 휴대폰 표시가 다른 줄 {phoneDiffs}개");
            Section(report, "변환에만 있는 줄", onlyConverted);
            Section(report, "기존에만 있는 줄", onlyExisting);
            Section(report, "일치한 줄의 값 차이", fieldDiffs);
            return report.ToString();
        }

        static string Key(StoryNode n) => n.type + "|" + (n.speaker ?? "") + "|" + (n.text ?? "") + "|" + (n.branch ?? "");
        static string Options(StoryNode n) => string.Join(" || ", n.options.Select(o => o.branch + ":" + o.text));
        static string Branch(StoryNode n) => string.IsNullOrEmpty(n.branch) ? "" : "<" + n.branch + "> ";
        static string Short(string s) => s == null ? "" : s.Length > 60 ? s.Substring(0, 60) + "…" : s;
        static string Percent(int part, int whole) => whole == 0 ? "-" : (100.0 * part / whole).ToString("0.0") + "%";

        static void Section(StringBuilder report, string title, List<string> lines)
        {
            report.AppendLine($"   [{title}] {lines.Count}개");
            foreach (var line in lines) report.AppendLine(line);
        }
    }
}
