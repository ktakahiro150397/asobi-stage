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
using static System.Runtime.InteropServices.JavaScript.JSType;
using System.Threading.Tasks;

namespace AsobiStage.cls
{
    /// <summary>
    /// アソビストアデータ取得(m3u8
    /// </summary>
    class GetMediaFileFromm3u8Asobi: IGetMediaFile
    {
        private string _aes128keyPath;
        private byte[] _aes128key;

        private FileInfo _m3u8Path;
        private Uri _baseUrl;
        private DirectoryInfo _dest;
        private DirectoryInfo _temp;
        private int _downloadDelayMs;

        private List<string> _mediaFiles;

        /// <summary>
        /// メディアファイルを取得する対象データと保存先を使用して初期化します。
        /// </summary>
        /// <param name="aes128keyPath">復号化に使用するAES128キー</param>
        /// <param name="m3u8Path">m3u8ファイルパス。</param>
        /// <param name="baseUrl">ファイルをダウンロードするベースURL。</param>
        /// <param name="dest">保存先フォルダパス。</param>
        public GetMediaFileFromm3u8Asobi(string aes128keyPath, string m3u8Path, string baseUrl,string dest,int downloadDelay)
        {
            _aes128keyPath = aes128keyPath;
            _aes128key = File.ReadAllBytes(aes128keyPath);

            _m3u8Path = new FileInfo(m3u8Path);
            _baseUrl = new Uri(baseUrl);
            _dest = new DirectoryInfo(dest);
            _temp = new DirectoryInfo(Path.Combine(dest, "temp"));
            _downloadDelayMs = downloadDelay;

            if (!_dest.Exists)
            {
                _dest.Create();
            }
            if (!_temp.Exists)
            {
                _temp.Create();
            }

            // TODO : m3u8ファイルからダウンロード対象のファイル名を取得
            _mediaFiles = m3u8Parser.GetFileNameList(m3u8Path, @"^.*\.ts$");

            // ffmpeg用のinputs.txtを作成
            using (var fs = new FileStream(Path.Combine(_dest.FullName, "inputs.txt"), FileMode.Create))
            {
                using (var sw = new StreamWriter(fs))
                {
                    foreach (var targetFileName in _mediaFiles)
                    {
                        sw.WriteLine("file './" + targetFileName + "'");
                    }
                }
            }
        }

        /// <summary>
        /// <see cref="Har"/>クラスデータから、動画データを取得し、AES128の復号化を行って保存します。
        /// </summary>
        /// <returns>成功した場合true。失敗した場合false。</returns>
        public async Task SaveVideo()
        {
            using (Aes aes = Aes.Create())
            {
                aes.Key = _aes128key;
                aes.Padding = PaddingMode.PKCS7;
                aes.Mode = CipherMode.CBC;

                Console.WriteLine("AES128key: " + BitConverter.ToString(_aes128key));
                Console.WriteLine("");

                foreach(var targetFileName in _mediaFiles)
                {
                    Console.WriteLine("FileName: " + targetFileName);

                    // ベースURLから一時フォルダへファイルをダウンロード
                    var targetFileUrl = new Uri(_baseUrl, targetFileName);
                    var targetFilePath = Path.Combine(_dest.FullName, targetFileName);
                    // DataDownloader.DownloadFile(targetFileUrl.ToString(), _temp.FullName, targetFileName);
                    await DataDownloader.DownloadFileAsync(targetFileUrl.ToString(), _temp.FullName, targetFileName);
                    Console.WriteLine("FileName: " + targetFileName + " Download OK");

                    // 動画ファイル名のインデックスを取得
                    // index_2m_00002.ts -> 2
                    // IVに設定
                    UInt128 index = 0;
                    System.Text.RegularExpressions.Regex regex = new System.Text.RegularExpressions.Regex(@"index_(\d+)m_(\d+).ts");
                    var match = regex.Match(targetFileName);
                    if (match.Success && match.Groups.Count >= 3)
                    {
                        index = UInt128.Parse(match.Groups[2].Value);
                    }
                    else
                    {
                        Console.WriteLine("FileName: " + targetFileName + " NG(Cannot get Initialize Vector from its file name)");
                        continue;
                    }
                    byte[] iv = getIVByteArray(index);
                    aes.IV = iv;
                    Console.WriteLine("Initialize Vector: " + BitConverter.ToString(iv));


                    // 一時フォルダへダウンロードしたファイルを復号化
                    using (var cryptFs = new FileStream(Path.Combine(_temp.FullName, targetFileName), FileMode.Open))
                    {
                        using (var fsOut = new FileStream(targetFilePath, FileMode.Create))
                        {
                            using (CryptoStream cs = new CryptoStream(cryptFs, aes.CreateDecryptor(), CryptoStreamMode.Read))
                            {
                                int byteData;
                                while ((byteData = cs.ReadByte()) != -1)
                                {
                                    fsOut.WriteByte((byte)byteData);
                                }
                            }
                        }
                    }

                    Console.WriteLine("FileName: " + targetFileName + " Decrypt OK");
                    Console.WriteLine("");

                    System.Threading.Thread.Sleep(_downloadDelayMs);
                }

                Console.WriteLine("Complete");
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

        public void SaveFile(ISearchCondition searchCondition)
        {
            throw new NotImplementedException();
        }

        void IGetMediaFile.SaveVideo(ISearchCondition searchCondition)
        {
            throw new NotImplementedException();
        }
    }
}
