using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace HT.Framework
{
    /// <summary>
    /// INI配置文件读取器
    /// </summary>
    public sealed class INIParser
    {
        private static readonly INIParser CommonINIParser = new INIParser();

        /// <summary>
        /// 写入配置数据
        /// </summary>
        /// <param name="section">配置单元</param>
        /// <param name="key">键</param>
        /// <param name="value">值</param>
        /// <param name="path">配置文件路径</param>
        public static void WriteIniData(string section, string key, string value, string path)
        {
            if (string.IsNullOrEmpty(path))
                return;

            if (CommonINIParser.FilePath != path)
            {
                CommonINIParser.Open(path);
            }

            CommonINIParser.WriteValue(section, key, value);
            CommonINIParser.Save();
        }
        /// <summary>
        /// 读取配置数据
        /// </summary>
        /// <param name="section">配置单元</param>
        /// <param name="key">键</param>
        /// <param name="defaultvalue">缺省值</param>
        /// <param name="path">配置文件路径</param>
        /// <returns>读取到的值</returns>
        public static string ReadIniData(string section, string key, string defaultvalue, string path)
        {
            if (string.IsNullOrEmpty(path))
                return defaultvalue;

            if (CommonINIParser.FilePath != path)
            {
                CommonINIParser.Open(path);
            }

            return CommonINIParser.ReadValue(section, key, defaultvalue);
        }

        private readonly object _lock = new object();
        private readonly Dictionary<string, Section> _sections = new Dictionary<string, Section>();
        private readonly List<string> _sectionNames = new List<string>();
        private bool _isDirty = false;

        /// <summary>
        /// 文件路径（为 null 时仅内存操作）
        /// </summary>
        public string FilePath { get; private set; } = null;
        /// <summary>
        /// 最近一次加载、保存的原始文本（Save 后更新）
        /// </summary>
        public string RawText { get; private set; } = string.Empty;

        /// <summary>
        /// 打开配置文件（文件不存在则创建空文件并视为空配置）
        /// </summary>
        /// <param name="path">文件路径</param>
        /// <exception cref="ArgumentException">文件路径为空</exception>
        public void Open(string path)
        {
            if (string.IsNullOrEmpty(path)) throw new ArgumentException("path is null or empty", nameof(path));

            lock (_lock)
            {
                FilePath = path;
                if (File.Exists(path))
                {
                    RawText = File.ReadAllText(path);
                }
                else
                {
                    string dir = Path.GetDirectoryName(path);
                    if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                        Directory.CreateDirectory(dir);

                    File.WriteAllText(path, string.Empty);
                    RawText = string.Empty;
                }

                ParseInto(RawText);
                _isDirty = false;
            }
        }
        /// <summary>
        /// 打开配置文件（从字符串加载，不写入外部文件）
        /// </summary>
        /// <param name="text">字符串</param>
        public void OpenFromString(string text)
        {
            lock (_lock)
            {
                FilePath = null;
                RawText = text ?? string.Empty;

                ParseInto(RawText);
                _isDirty = false;
            }
        }
        /// <summary>
        /// 保存配置文件（如果配置文件路径存在，则会写入文件）
        /// </summary>
        public void Save()
        {
            lock (_lock)
            {
                if (!_isDirty)
                    return;

                RawText = BuildText();

                if (!string.IsNullOrEmpty(FilePath))
                {
                    File.WriteAllText(FilePath, RawText);
                }
                _isDirty = false;
            }
        }

        /// <summary>
        /// 读取配置
        /// </summary>
        /// <param name="sectionName">配置单元名称</param>
        /// <param name="key">键</param>
        /// <param name="defaultValue">缺省值</param>
        /// <returns>值</returns>
        public string ReadValue(string sectionName, string key, string defaultValue)
        {
            lock (_lock)
            {
                if (_sections.TryGetValue(sectionName, out Section section))
                {
                    section.GetValueByKey(key, out string value, defaultValue);
                    return value;
                }
                return defaultValue;
            }
        }
        /// <summary>
        /// 读取配置
        /// </summary>
        /// <param name="sectionName">配置单元名称</param>
        /// <param name="key">键</param>
        /// <param name="defaultValue">缺省值</param>
        /// <returns>值</returns>
        public bool ReadValue(string sectionName, string key, bool defaultValue)
        {
            string stringValue = ReadValue(sectionName, key, null);
            if (stringValue == null)
                return defaultValue;

            if (int.TryParse(stringValue, out int value))
                return (value != 0);

            return defaultValue;
        }
        /// <summary>
        /// 读取配置
        /// </summary>
        /// <param name="sectionName">配置单元名称</param>
        /// <param name="key">键</param>
        /// <param name="defaultValue">缺省值</param>
        /// <returns>值</returns>
        public int ReadValue(string sectionName, string key, int defaultValue)
        {
            string stringValue = ReadValue(sectionName, key, null);
            if (stringValue == null)
                return defaultValue;

            if (int.TryParse(stringValue, out int value))
                return value;

            return defaultValue;
        }
        /// <summary>
        /// 读取配置
        /// </summary>
        /// <param name="sectionName">配置单元名称</param>
        /// <param name="key">键</param>
        /// <param name="defaultValue">缺省值</param>
        /// <returns>值</returns>
        public long ReadValue(string sectionName, string key, long defaultValue)
        {
            string stringValue = ReadValue(sectionName, key, null);
            if (stringValue == null)
                return defaultValue;

            if (long.TryParse(stringValue, out long value))
                return value;

            return defaultValue;
        }
        /// <summary>
        /// 读取配置
        /// </summary>
        /// <param name="sectionName">配置单元名称</param>
        /// <param name="key">键</param>
        /// <param name="defaultValue">缺省值</param>
        /// <returns>值</returns>
        public float ReadValue(string sectionName, string key, float defaultValue)
        {
            string stringValue = ReadValue(sectionName, key, null);
            if (stringValue == null)
                return defaultValue;

            if (float.TryParse(stringValue, out float value))
                return value;

            return defaultValue;
        }
        /// <summary>
        /// 读取配置
        /// </summary>
        /// <param name="sectionName">配置单元名称</param>
        /// <param name="key">键</param>
        /// <param name="defaultValue">缺省值</param>
        /// <returns>值</returns>
        public double ReadValue(string sectionName, string key, double defaultValue)
        {
            string stringValue = ReadValue(sectionName, key, null);
            if (stringValue == null)
                return defaultValue;

            if (double.TryParse(stringValue, out double value))
                return value;

            return defaultValue;
        }
        /// <summary>
        /// 读取一个单元中的所有配置
        /// </summary>
        /// <param name="sectionName">配置单元名称</param>
        /// <param name="outputKeys">输出到 key 列表</param>
        /// <param name="outputValues">输出到 value 列表</param>
        public void ReadAllValue(string sectionName, List<string> outputKeys, List<string> outputValues)
        {
            if (outputKeys == null) outputKeys = new List<string>();
            if (outputValues == null) outputValues = new List<string>();

            lock (_lock)
            {
                if (_sections.TryGetValue(sectionName, out Section section))
                {
                    section.GetAllValue(outputKeys, outputValues);
                }
            }
        }

        /// <summary>
        /// 写入配置
        /// </summary>
        /// <param name="sectionName">配置单元名称</param>
        /// <param name="key">键</param>
        /// <param name="value">值</param>
        public void WriteValue(string sectionName, string key, string value)
        {
            if (sectionName == null) throw new ArgumentNullException(nameof(sectionName));
            if (key == null) throw new ArgumentNullException(nameof(key));

            lock (_lock)
            {
                if (!_sections.TryGetValue(sectionName, out Section section))
                {
                    section = new Section(sectionName);
                    _sections.Add(sectionName, section);
                    _sectionNames.Add(sectionName);
                }

                section.SetValueByKey(key, value);
                _isDirty = true;
            }
        }
        /// <summary>
        /// 写入配置
        /// </summary>
        /// <param name="sectionName">配置单元名称</param>
        /// <param name="key">键</param>
        /// <param name="value">值</param>
        public void WriteValue(string sectionName, string key, bool value)
        {
            WriteValue(sectionName, key, value ? "1" : "0");
        }
        /// <summary>
        /// 写入配置
        /// </summary>
        /// <param name="sectionName">配置单元名称</param>
        /// <param name="key">键</param>
        /// <param name="value">值</param>
        public void WriteValue(string sectionName, string key, int value)
        {
            WriteValue(sectionName, key, value.ToString(CultureInfo.InvariantCulture));
        }
        /// <summary>
        /// 写入配置
        /// </summary>
        /// <param name="sectionName">配置单元名称</param>
        /// <param name="key">键</param>
        /// <param name="value">值</param>
        public void WriteValue(string sectionName, string key, long value)
        {
            WriteValue(sectionName, key, value.ToString(CultureInfo.InvariantCulture));
        }
        /// <summary>
        /// 写入配置
        /// </summary>
        /// <param name="sectionName">配置单元名称</param>
        /// <param name="key">键</param>
        /// <param name="value">值</param>
        public void WriteValue(string sectionName, string key, float value)
        {
            WriteValue(sectionName, key, value.ToString(CultureInfo.InvariantCulture));
        }
        /// <summary>
        /// 写入配置
        /// </summary>
        /// <param name="sectionName">配置单元名称</param>
        /// <param name="key">键</param>
        /// <param name="value">值</param>
        public void WriteValue(string sectionName, string key, double value)
        {
            WriteValue(sectionName, key, value.ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>
        /// 是否存在指定的数据单元名称
        /// </summary>
        /// <param name="sectionName">数据单元名称</param>
        /// <returns>是否存在</returns>
        public bool IsSectionExists(string sectionName)
        {
            lock (_lock)
            {
                return _sections.ContainsKey(sectionName);
            }
        }
        /// <summary>
        /// 是否存在指定的键名称
        /// </summary>
        /// <param name="sectionName">数据单元名称</param>
        /// <param name="key">键名称</param>
        /// <returns>是否存在</returns>
        public bool IsKeyExists(string sectionName, string key)
        {
            lock (_lock)
            {
                if (_sections.TryGetValue(sectionName, out Section section))
                {
                    return section.IsExistsKey(key);
                }
                return false;
            }
        }
        /// <summary>
        /// 删除数据单元
        /// </summary>
        /// <param name="sectionName">数据单元名称</param>
        public void SectionDelete(string sectionName)
        {
            lock (_lock)
            {
                if (_sections.ContainsKey(sectionName))
                {
                    _sections.Remove(sectionName);
                    _sectionNames.Remove(sectionName);
                    _isDirty = true;
                }
            }
        }
        /// <summary>
        /// 删除键
        /// </summary>
        /// <param name="sectionName">数据单元名称</param>
        /// <param name="key">键名称</param>
        public void KeyDelete(string sectionName, string key)
        {
            lock (_lock)
            {
                if (_sections.TryGetValue(sectionName, out Section section))
                {
                    section.DeleteKey(key);
                    _isDirty = true;
                }
            }
        }

        private void ParseInto(string text)
        {
            _sections.Clear();
            _sectionNames.Clear();

            if (string.IsNullOrEmpty(text)) 
                return;

            ReadOnlySpan<char> span = text.AsSpan();
            Section currentSection = null;

            int pos = 0;
            while (pos < span.Length)
            {
                int nl = span.Slice(pos).IndexOf('\n');
                ReadOnlySpan<char> line;
                int nextPos;
                if (nl < 0)
                {
                    line = span.Slice(pos);
                    nextPos = span.Length;
                }
                else
                {
                    line = span.Slice(pos, nl);
                    nextPos = pos + nl + 1;
                }
                pos = nextPos;

                line = Trim(line);

                if (line.IsEmpty) 
                    continue;

                // 注释
                if (line[0] == ';' || line[0] == '#')
                    continue;

                // [section]
                if (line[0] == '[')
                {
                    int end = line.LastIndexOf(']');
                    if (end > 0)
                    {
                        var nameSpan = Trim(line.Slice(1, end - 1));
                        if (!nameSpan.IsEmpty)
                        {
                            string name = new string(nameSpan);
                            if (_sections.ContainsKey(name))
                            {
                                currentSection = _sections[name];
                            }
                            else
                            {
                                currentSection = new Section(name);
                                _sections.Add(name, currentSection);
                                _sectionNames.Add(name);
                            }
                        }
                        continue;
                    }
                }

                // key=value
                if (currentSection != null)
                {
                    int eq = line.IndexOf('=');
                    // 无 '=' 或 '=' 在开头，视为注释、或无效
                    if (eq <= 0) 
                        continue;

                    var keySpan = Trim(line.Slice(0, eq));
                    if (keySpan.IsEmpty) 
                        continue;

                    var valSpan = Trim(line.Slice(eq + 1));

                    string k = new string(keySpan);
                    string v = new string(valSpan);

                    currentSection.SetValueByKey(k, v);
                }
            }
        }
        private string BuildText()
        {
            StringToolkit.BeginConcat();
            for (int i = 0; i < _sectionNames.Count; i++)
            {
                Section section = _sections[_sectionNames[i]];
                StringToolkit.Concat('[');
                StringToolkit.Concat(section.SectionName);
                StringToolkit.Concat("]\r\n");
                section.BuildText(StringToolkit.GetConcatInstance());
                StringToolkit.Concat("\r\n");
            }
            return StringToolkit.EndConcat();
        }
        private static ReadOnlySpan<char> Trim(ReadOnlySpan<char> s)
        {
            int start = 0, end = s.Length - 1;
            while (start <= end && char.IsWhiteSpace(s[start])) start++;
            while (end >= start && char.IsWhiteSpace(s[end])) end--;
            return start > end ? ReadOnlySpan<char>.Empty : s.Slice(start, end - start + 1);
        }

        private class Section
        {
            public string SectionName;

            private readonly Dictionary<string, string> _keyValues = new Dictionary<string, string>();
            private readonly List<string> _keys = new List<string>();

            public Section(string sectionName)
            {
                SectionName = sectionName;
            }

            /// <summary>
            /// 是否存在指定的 key
            /// </summary>
            /// <param name="key">key</param>
            public bool IsExistsKey(string key)
            {
                return _keyValues.ContainsKey(key);
            }
            /// <summary>
            /// 通过 key 获取 value
            /// </summary>
            /// <param name="key">key</param>
            /// <param name="value">value</param>
            /// <param name="defaultValue">缺省值</param>
            /// <returns>是否存在key</returns>
            public bool GetValueByKey(string key, out string value, string defaultValue)
            {
                if (_keyValues.ContainsKey(key))
                {
                    value = _keyValues[key];
                    return true;
                }
                else
                {
                    value = defaultValue;
                    return false;
                }
            }
            /// <summary>
            /// 获取所有的 value
            /// </summary>
            /// <param name="outputKeys">输出到 key 列表</param>
            /// <param name="outputValues">输出到 value 列表</param>
            public void GetAllValue(List<string> outputKeys, List<string> outputValues)
            {
                foreach (var item in _keyValues)
                {
                    outputKeys.Add(item.Key);
                    outputValues.Add(item.Value);
                }
            }
            /// <summary>
            /// 通过 key 设置 value
            /// </summary>
            /// <param name="key">key</param>
            /// <param name="value">value</param>
            public void SetValueByKey(string key, string value)
            {
                if (_keyValues.ContainsKey(key))
                {
                    _keyValues[key] = value;
                }
                else
                {
                    _keyValues.Add(key, value);
                    _keys.Add(key);
                }
            }
            /// <summary>
            /// 删除 key
            /// </summary>
            /// <param name="key">key</param>
            public void DeleteKey(string key)
            {
                if (_keyValues.ContainsKey(key))
                {
                    _keyValues.Remove(key);
                    _keys.Remove(key);
                }
            }
            /// <summary>
            /// 按顺序输出文本
            /// </summary>
            public void BuildText(StringBuilder stringBuilder)
            {
                for (int i = 0; i < _keys.Count; i++)
                {
                    string key = _keys[i];
                    string value = _keyValues[key] ?? string.Empty;
                    stringBuilder.Append(key);
                    stringBuilder.Append("=");
                    stringBuilder.Append(value);
                    stringBuilder.Append("\r\n");
                }
            }
        }
    }
}