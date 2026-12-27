using System;
using System.Collections.Generic;
using System.Text;
using System.Net;
using System.IO;
using System.Threading.Tasks;
using System.Net.Http;

namespace AsobiStage.cls
{

    class DataDownloader
    {
        public static void DownloadFile(string url,string destFolder,string fileName)
        {
            using (var wc = new WebClient())
            {
                wc.DownloadFile(new Uri(url), Path.Combine(destFolder, fileName));
            }
        }

        public static async Task DownloadFileAsync(string url, string destFolder, string fileName)
        {
            using (var client = new HttpClient())
            {
                // TODO:リクエストに失敗
                // bnid_clone_session_id
                // bnid_clone_session
                // OptanonAlertBoxClosed
                // OptanonConsent
                // consentId

                // リクエストヘッダの設定が必要？

                client.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36");
                client.DefaultRequestHeaders.Add("Referer", "https://asobistage.asobistore.jp/");
                client.DefaultRequestHeaders.Add("sec-ch-ua", "\"Google Chrome\"; v = \"131\", \"Chromium\"; v = \"131\", \"Not_A Brand\"; v = \"24\"");

                var response = await client.GetAsync(url);
                response.EnsureSuccessStatusCode();

                var filePath = Path.Combine(destFolder, fileName);
                using (var fs = new FileStream(filePath, FileMode.Create))
                {
                    await response.Content.CopyToAsync(fs);
                }
            }
        }
    }
}
