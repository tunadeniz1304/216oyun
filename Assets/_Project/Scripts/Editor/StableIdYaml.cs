#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace HouseEdge.Editor
{
    /// <summary>
    /// QA18 fix T1 (REV-07 / TECH18-01): SceneBuilder her rebuild'de yeni
    /// GameObject'ler kurup SaveAsPrefabAsset/SaveScene ile kaydettiginde
    /// Unity tum yerel fileID'leri yeniler; sahnelerdeki prefab-instance
    /// override hedefleri ve sahneler arasi referanslar bayatlar. Bu yardimci
    /// eski ve yeni YAML'i hiyerarsi yolu + bilesen kimligi uzerinden eslestirip
    /// yeni dosyadaki yerel ID'leri eski ID'lerle degistirir. Boylece rebuild
    /// idempotenttir: ikinci kosu dosya diff'i uretmez.
    /// </summary>
    public static class StableIdYaml
    {
        private static readonly Regex HeaderPattern = new Regex(
            @"^--- !u!(?<class>\d+) &(?<id>-?\d+)(?<stripped> stripped)?\s*$",
            RegexOptions.Multiline | RegexOptions.Compiled);

        private static readonly Regex FileIdRefPattern = new Regex(
            @"\{fileID: (?<id>-?\d+)\}",
            RegexOptions.Compiled);

        private static readonly Regex RidPattern = new Regex(
            @"(?<prefix>\brid: )(?<id>-?\d+)",
            RegexOptions.Compiled);

        private sealed class Block
        {
            public long Id;
            public string ClassId;
            public string TypeName;
            public bool Stripped;
            public string Body;
            public int Order;
            public int Start;
            public int End;
        }

        /// <summary>Prefab YAML'indeki yerel fileID'leri eski prefab'in ID'leriyle eslestirir.</summary>
        public static string RemapPrefabYaml(string oldYaml, string newYaml)
        {
            return RemapYaml(oldYaml, newYaml);
        }

        /// <summary>Scene YAML'indeki yerel fileID'leri (prefab instance + stripped dahil) eski sahnenin ID'leriyle eslestirir.</summary>
        public static string RemapSceneYaml(string oldYaml, string newYaml)
        {
            return RemapYaml(oldYaml, newYaml);
        }

        private static string RemapYaml(string oldYaml, string newYaml)
        {
            if (string.IsNullOrEmpty(oldYaml) || string.IsNullOrEmpty(newYaml))
            {
                return newYaml ?? "";
            }

            List<Block> oldBlocks = ParseBlocks(oldYaml);
            List<Block> newBlocks = ParseBlocks(newYaml);
            if (newBlocks.Count == 0)
            {
                return newYaml;
            }
            Dictionary<string, long> oldMap = BuildIdentityMap(oldYaml, oldBlocks);
            Dictionary<string, long> newMap = BuildIdentityMap(newYaml, newBlocks);
            var remap = new Dictionary<long, long>();
            var oldIdKey = new Dictionary<long, string>();
            var newIdKey = new Dictionary<long, string>();
            foreach (KeyValuePair<string, long> pair in oldMap)
            {
                oldIdKey[pair.Value] = pair.Key;
            }
            foreach (KeyValuePair<string, long> pair in newMap)
            {
                newIdKey[pair.Value] = pair.Key;
            }
            foreach (KeyValuePair<string, long> pair in newMap)
            {
                long oldId;
                if (pair.Key.Length > 0 && oldMap.TryGetValue(pair.Key, out oldId) && oldId != pair.Value)
                {
                    remap[pair.Value] = oldId;
                }
            }

            // Unity SerializedReference rid degerleri (or. Light2D Secim
            // kaynagi) her kaydetmede artan bir sayacla degisir; eski blokla
            // eslesen yeni bloktaki rid'leri eski degerlere bagla.
            var oldBlockById = new Dictionary<long, Block>();
            for (int i = 0; i < oldBlocks.Count; i++) oldBlockById[oldBlocks[i].Id] = oldBlocks[i];
            var ridRemap = new Dictionary<long, long>();
            for (int i = 0; i < newBlocks.Count; i++)
            {
                Block newBlock = newBlocks[i];
                string identityKey;
                if (!newIdKey.TryGetValue(newBlock.Id, out identityKey) || string.IsNullOrEmpty(identityKey)) continue;
                long oldId;
                Block oldBlock;
                if (!oldMap.TryGetValue(identityKey, out oldId) || !oldBlockById.TryGetValue(oldId, out oldBlock)) continue;
                List<long> oldRids = CollectPositiveRids(oldYaml.Substring(oldBlock.Start, oldBlock.End - oldBlock.Start));
                List<long> newRids = CollectPositiveRids(newYaml.Substring(newBlock.Start, newBlock.End - newBlock.Start));
                int count = Math.Min(oldRids.Count, newRids.Count);
                for (int r = 0; r < count; r++)
                {
                    if (!ridRemap.ContainsKey(newRids[r])) ridRemap[newRids[r]] = oldRids[r];
                }
            }

            // Bloklari eski dosyanin sirasina gore yeniden siralar; Unity'nin
            // SaveAsPrefabAsset/SaveScene blok sirasi her kosuda degisebilir.
            var chunkById = new Dictionary<long, string>();
            for (int i = 0; i < newBlocks.Count; i++)
            {
                Block block = newBlocks[i];
                string chunk = newYaml.Substring(block.Start, block.End - block.Start);
                chunkById[block.Id] = RemapChunk(chunk, remap, ridRemap);
            }

            var result = new System.Text.StringBuilder();
            int preambleEnd = newBlocks[0].Start;
            if (preambleEnd > 0) result.Append(newYaml, 0, preambleEnd);
            var placed = new HashSet<long>();
            for (int i = 0; i < oldBlocks.Count; i++)
            {
                string key;
                if (!oldIdKey.TryGetValue(oldBlocks[i].Id, out key) || string.IsNullOrEmpty(key)) continue;
                long newId;
                if (!newMap.TryGetValue(key, out newId)) continue;
                if (!placed.Add(newId)) continue;
                string chunk;
                if (chunkById.TryGetValue(newId, out chunk)) result.Append(chunk);
            }
            var remaining = new List<KeyValuePair<string, long>>();
            for (int i = 0; i < newBlocks.Count; i++)
            {
                Block block = newBlocks[i];
                if (placed.Contains(block.Id)) continue;
                string key;
                if (!newIdKey.TryGetValue(block.Id, out key) || string.IsNullOrEmpty(key))
                {
                    key = "~" + block.ClassId + ":" + block.TypeName + ":" + chunkById[block.Id];
                }
                remaining.Add(new KeyValuePair<string, long>(key, block.Id));
            }
            remaining.Sort(delegate (KeyValuePair<string, long> a, KeyValuePair<string, long> b)
            {
                int cmp = string.CompareOrdinal(a.Key, b.Key);
                return cmp != 0 ? cmp : a.Value.CompareTo(b.Value);
            });
            for (int i = 0; i < remaining.Count; i++)
            {
                result.Append(chunkById[remaining[i].Value]);
            }
            return result.ToString();
        }

        private static List<long> CollectPositiveRids(string chunk)
        {
            var result = new List<long>();
            foreach (Match match in RidPattern.Matches(chunk))
            {
                long id = ParseId(match.Groups["id"].Value);
                if (id > 0 && !result.Contains(id)) result.Add(id);
            }
            return result;
        }

        private static string RemapChunk(string chunk, Dictionary<long, long> remap, Dictionary<long, long> ridRemap)
        {
            if (remap.Count == 0 && ridRemap.Count == 0) return chunk;
            string result = HeaderPattern.Replace(chunk, delegate (Match match)
            {
                long id = ParseId(match.Groups["id"].Value);
                long mapped;
                if (!remap.TryGetValue(id, out mapped))
                {
                    return match.Value;
                }
                string className = match.Groups["class"].Value;
                string stripped = match.Groups["stripped"].Success ? " stripped" : "";
                return "--- !u!" + className + " &" + mapped.ToString(CultureInfo.InvariantCulture) + stripped;
            });
            result = FileIdRefPattern.Replace(result, delegate (Match match)
            {
                long id = ParseId(match.Groups["id"].Value);
                long mapped;
                if (!remap.TryGetValue(id, out mapped))
                {
                    return match.Value;
                }
                return "{fileID: " + mapped.ToString(CultureInfo.InvariantCulture) + "}";
            });
            if (ridRemap.Count > 0)
            {
                result = RidPattern.Replace(result, delegate (Match match)
                {
                    long id = ParseId(match.Groups["id"].Value);
                    long mapped;
                    if (!ridRemap.TryGetValue(id, out mapped))
                    {
                        return match.Value;
                    }
                    return match.Groups["prefix"].Value + mapped.ToString(CultureInfo.InvariantCulture);
                });
            }
            return result;
        }

        private static long ParseId(string text)
        {
            long value;
            long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
            return value;
        }

        private static List<Block> ParseBlocks(string yaml)
        {
            var blocks = new List<Block>();
            MatchCollection matches = HeaderPattern.Matches(yaml);
            for (int i = 0; i < matches.Count; i++)
            {
                Match match = matches[i];
                int bodyStart = match.Index + match.Length;
                if (bodyStart < yaml.Length && yaml[bodyStart] == '\r') bodyStart++;
                if (bodyStart < yaml.Length && yaml[bodyStart] == '\n') bodyStart++;
                int bodyEnd = i + 1 < matches.Count ? matches[i + 1].Index : yaml.Length;
                string body = bodyStart <= bodyEnd ? yaml.Substring(bodyStart, bodyEnd - bodyStart) : "";
                string typeName = "";
                int lineEnd = body.IndexOf('\n');
                string firstLine = lineEnd >= 0 ? body.Substring(0, lineEnd) : body;
                int colon = firstLine.IndexOf(':');
                if (colon > 0) typeName = firstLine.Substring(0, colon).Trim();
                blocks.Add(new Block
                {
                    Id = ParseId(match.Groups["id"].Value),
                    ClassId = match.Groups["class"].Value,
                    TypeName = typeName,
                    Stripped = match.Groups["stripped"].Success,
                    Body = body,
                    Order = i,
                    Start = match.Index,
                    End = bodyEnd,
                });
            }
            return blocks;
        }

        private static string MatchValue(string body, string pattern)
        {
            Match match = Regex.Match(body, pattern);
            return match.Success ? match.Groups[1].Value.Trim() : null;
        }

        private static long MatchId(string body, string pattern)
        {
            Match match = Regex.Match(body, pattern);
            long value;
            if (match.Success && long.TryParse(match.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out value))
            {
                return value;
            }
            return 0;
        }

        private static List<long> MatchIdList(string body, string pattern)
        {
            var result = new List<long>();
            Match match = Regex.Match(body, pattern);
            if (!match.Success) return result;
            foreach (Match item in Regex.Matches(match.Groups[1].Value, @"- (?:component: )?\{fileID: (-?\d+)\}"))
            {
                long id;
                if (long.TryParse(item.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out id))
                {
                    result.Add(id);
                }
            }
            return result;
        }

        private static Dictionary<string, long> BuildIdentityMap(string yaml)
        {
            return BuildIdentityMap(yaml, ParseBlocks(yaml));
        }

        private static Dictionary<string, long> BuildIdentityMap(string yaml, List<Block> blocks)
        {
            var byId = new Dictionary<long, Block>();
            var identities = new Dictionary<string, long>();
            var goName = new Dictionary<long, string>();
            var goComponents = new Dictionary<long, List<long>>();
            var transformGo = new Dictionary<long, long>();
            var transformFather = new Dictionary<long, long>();
            var declaredChildren = new Dictionary<long, List<long>>();
            var componentToGo = new Dictionary<long, long>();
            var monoScript = new Dictionary<long, string>();
            var piSourceGuid = new Dictionary<long, string>();
            var piParent = new Dictionary<long, long>();
            var piName = new Dictionary<long, string>();
            var strippedPi = new Dictionary<long, long>();
            var strippedSource = new Dictionary<long, string>();

            for (int i = 0; i < blocks.Count; i++)
            {
                Block block = blocks[i];
                byId[block.Id] = block;
                if (block.TypeName == "GameObject")
                {
                    Match m = Regex.Match(block.Body, @"(?m)^\s*m_Name:[ \t]*(.*)$");
                    string name = m.Success ? Unquote(m.Groups[1].Value.Trim()) : "";
                    goName[block.Id] = name;
                    List<long> comps = MatchIdList(block.Body,
                        @"m_Component:[ \t]*\r?\n((?:[ \t]*- component: \{fileID: -?\d+\}[ \t]*\r?\n)+)");
                    goComponents[block.Id] = comps;
                    for (int c = 0; c < comps.Count; c++)
                    {
                        componentToGo[comps[c]] = block.Id;
                    }
                }
                else if (block.TypeName == "Transform" || block.TypeName == "RectTransform")
                {
                    long go = MatchId(block.Body, @"m_GameObject: \{fileID: (-?\d+)\}");
                    long father = MatchId(block.Body, @"m_Father: \{fileID: (-?\d+)\}");
                    transformGo[block.Id] = go;
                    componentToGo[block.Id] = go;
                    transformFather[block.Id] = father;
                    List<long> children = MatchIdList(block.Body,
                        @"m_Children:[ \t]*\r?\n((?:[ \t]*- \{fileID: -?\d+\}[ \t]*\r?\n)+)");
                    declaredChildren[block.Id] = children;
                }
                else if (block.TypeName == "PrefabInstance")
                {
                    string guid = MatchValue(block.Body, @"m_SourcePrefab: \{fileID: \d+, guid: ([0-9a-f]+)");
                    long parent = MatchId(block.Body, @"m_TransformParent: \{fileID: (-?\d+)\}");
                    string name = "";
                    Match nameMatch = Regex.Match(block.Body,
                        @"propertyPath: m_Name\r?\n\s*value:[ \t]*(.*?)\r?\n");
                    if (nameMatch.Success) name = Unquote(nameMatch.Groups[1].Value.Trim());
                    piSourceGuid[block.Id] = guid ?? "";
                    piParent[block.Id] = parent;
                    piName[block.Id] = name;
                }
                else
                {
                    Match goMatch = Regex.Match(block.Body, @"^[ \t]*m_GameObject: \{fileID: (-?\d+)\}", RegexOptions.Multiline);
                    if (goMatch.Success)
                    {
                        long go;
                        if (long.TryParse(goMatch.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out go))
                        {
                            componentToGo[block.Id] = go;
                        }
                    }
                    if (block.TypeName == "MonoBehaviour")
                    {
                        string script = MatchValue(block.Body, @"m_Script: \{fileID: \d+, guid: ([0-9a-f]+)");
                        if (script != null) monoScript[block.Id] = script;
                    }
                }
                if (block.Stripped)
                {
                    long pi = MatchId(block.Body, @"m_PrefabInstance: \{fileID: (-?\d+)\}");
                    string srcGuid = MatchValue(block.Body, @"m_CorrespondingSourceObject: \{fileID: \d+, guid: ([0-9a-f]+)");
                    long srcId = MatchId(block.Body, @"m_CorrespondingSourceObject: \{fileID: (-?\d+), guid: ");
                    if (pi != 0)
                    {
                        strippedPi[block.Id] = pi;
                        strippedSource[block.Id] = (srcGuid ?? "") + ":" + srcId.ToString(CultureInfo.InvariantCulture);
                    }
                }
            }

            // GameObject -> Transform eslesmesi.
            var goTransform = new Dictionary<long, long>();
            foreach (KeyValuePair<long, long> pair in transformGo)
            {
                if (pair.Value != 0)
                {
                    goTransform[pair.Value] = pair.Key;
                }
            }
            foreach (KeyValuePair<long, List<long>> pair in goComponents)
            {
                for (int i = 0; i < pair.Value.Count; i++)
                {
                    Block comp;
                    if (byId.TryGetValue(pair.Value[i], out comp)
                        && (comp.TypeName == "Transform" || comp.TypeName == "RectTransform"))
                    {
                        goTransform[pair.Key] = comp.Id;
                        transformGo[comp.Id] = pair.Key;
                        break;
                    }
                }
            }

            // Cocuk transform listeleri: m_Children sirasini koru, eksikse m_Father'dan insa et.
            var childTransforms = new Dictionary<long, List<long>>();
            foreach (KeyValuePair<long, long> pair in transformFather)
            {
                long parent = pair.Value;
                if (parent == 0) continue;
                List<long> children;
                if (!childTransforms.TryGetValue(parent, out children))
                {
                    children = new List<long>();
                    childTransforms[parent] = children;
                }
                children.Add(pair.Key);
            }
            foreach (KeyValuePair<long, List<long>> pair in childTransforms)
            {
                List<long> declared;
                if (declaredChildren.TryGetValue(pair.Key, out declared) && declared.Count > 0)
                {
                    var ordered = new List<long>();
                    for (int i = 0; i < declared.Count; i++)
                    {
                        if (pair.Value.Contains(declared[i]) && !ordered.Contains(declared[i])) ordered.Add(declared[i]);
                    }
                    for (int i = 0; i < pair.Value.Count; i++)
                    {
                        if (!ordered.Contains(pair.Value[i])) ordered.Add(pair.Value[i]);
                    }
                    declaredChildren[pair.Key] = ordered;
                }
                else
                {
                    declaredChildren[pair.Key] = pair.Value;
                }
            }

            // Kok transformlar (m_Father == 0).
            var roots = new List<long>();
            foreach (KeyValuePair<long, long> pair in transformFather)
            {
                if (pair.Value == 0) roots.Add(pair.Key);
            }
            roots.Sort(delegate (long a, long b)
            {
                return byId[a].Order.CompareTo(byId[b].Order);
            });

            var goPath = new Dictionary<long, string>();
            var rootNameCounts = new Dictionary<string, int>();
            for (int i = 0; i < roots.Count; i++)
            {
                long go;
                if (!transformGo.TryGetValue(roots[i], out go) || go == 0) continue;
                string name;
                goName.TryGetValue(go, out name);
                if (name == null) name = "";
                int index;
                rootNameCounts.TryGetValue(name, out index);
                rootNameCounts[name] = index + 1;
                string path = name + (index > 0 ? "#" + index.ToString(CultureInfo.InvariantCulture) : "");
                AssignPaths(roots[i], path, transformGo, declaredChildren, goName, goPath, new HashSet<long>());
            }

            // GO kimlikleri.
            foreach (KeyValuePair<long, string> pair in goPath)
            {
                AddIdentity(identities, "GO:" + pair.Value, pair.Key);
            }
            // Normal GO bilesenleri (m_Component sirasi).
            foreach (KeyValuePair<long, string> pair in goPath)
            {
                long goId = pair.Key;
                string path = pair.Value;
                List<long> comps;
                if (!goComponents.TryGetValue(goId, out comps)) comps = new List<long>();
                var typeCounts = new Dictionary<string, int>();
                var seen = new HashSet<long>();
                for (int i = 0; i < comps.Count; i++)
                {
                    Block comp;
                    if (!byId.TryGetValue(comps[i], out comp)) continue;
                    if (comp.Stripped) continue;
                    seen.Add(comp.Id);
                    string sig = ComponentSignature(comp, monoScript);
                    int count;
                    typeCounts.TryGetValue(sig, out count);
                    typeCounts[sig] = count + 1;
                    AddIdentity(identities,
                        "C:" + path + ":" + sig + ":" + count.ToString(CultureInfo.InvariantCulture), comp.Id);
                }
                foreach (Block block in blocks)
                {
                    if (seen.Contains(block.Id) || block.Stripped) continue;
                    long owner;
                    if (!componentToGo.TryGetValue(block.Id, out owner) || owner != goId) continue;
                    if (block.TypeName == "GameObject" || block.TypeName == "Transform" || block.TypeName == "RectTransform") continue;
                    string sig = ComponentSignature(block, monoScript);
                    int count;
                    typeCounts.TryGetValue(sig, out count);
                    typeCounts[sig] = count + 1;
                    AddIdentity(identities,
                        "C:" + path + ":" + sig + ":" + count.ToString(CultureInfo.InvariantCulture), block.Id);
                }
            }

            // PrefabInstance kimlikleri.
            var piKey = new Dictionary<long, string>();
            var piBaseCounts = new Dictionary<string, int>();
            foreach (Block block in blocks)
            {
                if (block.TypeName != "PrefabInstance") continue;
                string guid = piSourceGuid[block.Id] ?? "";
                long parentT = piParent[block.Id];
                string parentPath = "ROOT";
                long parentGo;
                if (parentT != 0 && transformGo.TryGetValue(parentT, out parentGo) && goPath.ContainsKey(parentGo))
                {
                    parentPath = goPath[parentGo];
                }
                else if (parentT != 0 && piKey.ContainsKey(parentT))
                {
                    parentPath = "PI:" + piKey[parentT];
                }
                string name = piName[block.Id] ?? "";
                string baseKey = "PI:" + guid + ":" + parentPath + ":" + name;
                int count;
                piBaseCounts.TryGetValue(baseKey, out count);
                piBaseCounts[baseKey] = count + 1;
                string key = baseKey + ":" + count.ToString(CultureInfo.InvariantCulture);
                piKey[block.Id] = key;
                AddIdentity(identities, key, block.Id);
            }

            // Stripped bloklar.
            var strippedKeyById = new Dictionary<long, string>();
            var strippedBaseCounts = new Dictionary<string, int>();
            foreach (Block block in blocks)
            {
                if (!block.Stripped) continue;
                long pi;
                if (!strippedPi.TryGetValue(block.Id, out pi)) continue;
                string piKeyValue;
                if (!piKey.TryGetValue(pi, out piKeyValue)) piKeyValue = "PI_UNKNOWN_" + pi;
                string source;
                strippedSource.TryGetValue(block.Id, out source);
                string baseKey = "STR:" + piKeyValue + ":" + block.ClassId + ":" + (source ?? "");
                int count;
                strippedBaseCounts.TryGetValue(baseKey, out count);
                strippedBaseCounts[baseKey] = count + 1;
                string key = baseKey + ":" + count.ToString(CultureInfo.InvariantCulture);
                strippedKeyById[block.Id] = key;
                AddIdentity(identities, key, block.Id);
            }

            // Stripped GameObject'lere eklenmis bilesenler.
            var scompCounts = new Dictionary<string, int>();
            foreach (Block block in blocks)
            {
                if (block.Stripped) continue;
                if (block.TypeName == "GameObject" || block.TypeName == "Transform" || block.TypeName == "RectTransform") continue;
                long owner;
                if (!componentToGo.TryGetValue(block.Id, out owner)) continue;
                if (goPath.ContainsKey(owner)) continue;
                string strippedKey;
                if (!strippedKeyById.TryGetValue(owner, out strippedKey)) continue;
                string sig = ComponentSignature(block, monoScript);
                string baseKey = "SCOMP:" + strippedKey + ":" + sig;
                int count;
                scompCounts.TryGetValue(baseKey, out count);
                scompCounts[baseKey] = count + 1;
                AddIdentity(identities, baseKey + ":" + count.ToString(CultureInfo.InvariantCulture), block.Id);
            }

            // Kimliklendirilemeyen tekil sahne ayar bloklari (OcclusionCullingSettings,
            // RenderSettings, LightmapSettings, NavMeshSettings, SceneRoots...)
            // sinif+tip ile sabitlenir; boylece rebuild'de ayni konumda kalirlar.
            var assigned = new HashSet<long>();
            foreach (KeyValuePair<string, long> pair in identities) assigned.Add(pair.Value);
            for (int i = 0; i < blocks.Count; i++)
            {
                Block block = blocks[i];
                if (assigned.Contains(block.Id)) continue;
                AddIdentity(identities, "N:" + block.ClassId + ":" + block.TypeName, block.Id);
            }

            return identities;
        }

        private static void AssignPaths(long transformId, string path,
            Dictionary<long, long> transformGo,
            Dictionary<long, List<long>> childrenByTransform,
            Dictionary<long, string> goName,
            Dictionary<long, string> goPath,
            HashSet<long> visiting)
        {
            if (!visiting.Add(transformId)) return;
            long goId;
            if (!transformGo.TryGetValue(transformId, out goId) || goId == 0) return;
            goPath[goId] = path;
            List<long> children;
            if (!childrenByTransform.TryGetValue(transformId, out children)) children = new List<long>();
            var nameCounts = new Dictionary<string, int>();
            for (int i = 0; i < children.Count; i++)
            {
                long childTransform = children[i];
                long childGo;
                if (!transformGo.TryGetValue(childTransform, out childGo) || childGo == 0) continue;
                string childName;
                goName.TryGetValue(childGo, out childName);
                if (childName == null) childName = "";
                int index;
                nameCounts.TryGetValue(childName, out index);
                nameCounts[childName] = index + 1;
                string segment = childName + (index > 0 ? "#" + index.ToString(CultureInfo.InvariantCulture) : "");
                AssignPaths(childTransform, path + "/" + segment, transformGo, childrenByTransform, goName, goPath, visiting);
            }
            visiting.Remove(transformId);
        }

        private static string ComponentSignature(Block block, Dictionary<long, string> monoScript)
        {
            string sig = block.TypeName ?? "";
            string script;
            if (block.TypeName == "MonoBehaviour" && monoScript.TryGetValue(block.Id, out script))
            {
                sig += ":" + script;
            }
            return sig;
        }

        private static void AddIdentity(Dictionary<string, long> map, string key, long id)
        {
            if (map.ContainsKey(key))
            {
                int suffix = 2;
                while (map.ContainsKey(key + "@" + suffix.ToString(CultureInfo.InvariantCulture))) suffix++;
                key = key + "@" + suffix.ToString(CultureInfo.InvariantCulture);
            }
            map[key] = id;
        }

        private static string Unquote(string value)
        {
            if (string.IsNullOrEmpty(value)) return "";
            string trimmed = value.Trim();
            if (trimmed.Length >= 2 && trimmed[0] == '\'' && trimmed[trimmed.Length - 1] == '\'')
            {
                return trimmed.Substring(1, trimmed.Length - 2).Replace("''", "'");
            }
            if (trimmed.Length >= 2 && trimmed[0] == '"' && trimmed[trimmed.Length - 1] == '"')
            {
                return trimmed.Substring(1, trimmed.Length - 2);
            }
            return trimmed;
        }
    }
}
#endif
