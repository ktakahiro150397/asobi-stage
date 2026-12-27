using System;
using System.Collections.Generic;
using System.Text;
using AsobiStage.Model;
using System.Linq;
using System.IO;
using AsobiStage.Interface;
using static System.Net.Mime.MediaTypeNames;
using System.Security.Cryptography;
using System.Diagnostics;

namespace AsobiStage.cls
{
    /// <summary>
    /// アソビストアデータ取得
    /// </summary>
    class GetMediaFileFromHarAsobi : GetMediaFileFromHar
    {
        private string _aes128keyPath;
        private byte[] _aes128key;

        /// <summary>
        /// メディアファイルを取得する対象データと保存先を使用して初期化します。
        /// </summary>
        /// <param name="har">メディアファイルを取得する<see cref="Har"/>。</param>
        /// <param name="uri">メディアファイルの保存先。</param>
        public GetMediaFileFromHarAsobi(string aes128key_path, Har har, string uri) : base(har, uri)
        {
            _aes128keyPath = aes128key_path;
            _aes128key = File.ReadAllBytes(aes128key_path);
        }

        /// <summary>
        /// <see cref="Har"/>クラスデータから、動画データを取得し、AES128の復号化を行って保存します。
        /// </summary>
        /// <returns>成功した場合true。失敗した場合false。</returns>
        public void SaveVideo(ISearchCondition searchCondition)
        {
            //mimeTypeが"video"から始まっているデータを取得する
            var videoData = targetHar.log.entries.Where(entry => entry.response.content.mimeType.StartsWith("video")).ToList();

            //取得したデータのtextをそれぞれbase64でデコードする
            //デコードしたファイルを、保存先に保存する
            //ファイル名はrequestのurlのファイル名とする

            using (Aes aes = Aes.Create())
            {
                aes.Key = _aes128key;
                aes.Padding = PaddingMode.PKCS7;
                aes.Mode = CipherMode.CBC;

                Console.WriteLine("AES128key: " + BitConverter.ToString(_aes128key));
                Console.WriteLine("");

                foreach (var data in videoData)
                {
                    if (!(data.response.content.text == null))
                    {
                        var fileName = Path.GetFileName(data.request.url);
                        fileName = System.Text.RegularExpressions.Regex.Replace(fileName, "\\?.*", "");

                        // 動画ファイル名のインデックスを取得
                        // index_2m_00002.ts -> 2
                        // IVに設定
                        UInt128 index = 0;
                        System.Text.RegularExpressions.Regex regex = new System.Text.RegularExpressions.Regex(@"index_(\d+)m_(\d+).ts");
                        var match = regex.Match(fileName);
                        if (match.Success && match.Groups.Count >= 3)
                        {
                            index = UInt128.Parse(match.Groups[2].Value);
                        }
                        else
                        {
                            Console.WriteLine("FileName: " + fileName + " NG(Cannot get Initialize Vector from its file name)");
                            continue;
                        }
                        byte[] iv = getIVByteArray(index);
                        aes.IV = iv;

                        var outputFile = Path.Combine(dest, fileName);
                        Console.WriteLine("FileName: " + fileName);
                        Console.WriteLine("Initialize Vector: " + BitConverter.ToString(iv));

                        // 復号化するバイト配列を取得
                        var encrypted = Convert.FromBase64String(data.response.content.text);
                        using (FileStream fsOut = new FileStream(outputFile, FileMode.Create))
                        {
                            // 復号化して保存
                            DecryptAndSaveToStream(encrypted, aes, fsOut);
                        }
                        Console.WriteLine("FileName: " + fileName + " OK");
                    }
                }
            }
        }

        private byte[] getIVByteArray(UInt128 value)
        {
            var iv = new byte[16];

            byte[] ivValue = BitConverter.GetBytes(value);
            Array.Copy(ivValue, 0, iv, iv.Length - ivValue.Length, ivValue.Length);
            iv = iv.Reverse().ToArray();

            return iv;
        }


        private void DecryptAndSaveToStream(byte[] encrypted, Aes aes, Stream fsOut)
        {
            using (var fsCrypt = new MemoryStream(encrypted))
            {
                using (CryptoStream cs = new CryptoStream(fsCrypt, aes.CreateDecryptor(), CryptoStreamMode.Read))
                {
                    int byteData;
                    while ((byteData = cs.ReadByte()) != -1)
                    {
                        fsOut.WriteByte((byte)byteData);
                    }
                }
            }
        }
    }
}
