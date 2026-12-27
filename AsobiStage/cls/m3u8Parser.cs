using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AsobiStage.cls
{
    internal class m3u8Parser
    {
        public static List<string> GetFileNameList(string m3u8Path, string pattern)
        {
            var result = new List<string>();

            var regExp = new System.Text.RegularExpressions.Regex(pattern);

            using (var sr = new System.IO.StreamReader(m3u8Path))
            {
                while (!sr.EndOfStream)
                {
                    var line = sr.ReadLine();
                    if (line.StartsWith("#"))
                    {
                        //コメント行はスキップ
                        continue;
                    }

                    if (regExp.IsMatch(line))
                    {
                        result.Add(line);
                    }
                }
            }
            return result;
        }
    }
}
