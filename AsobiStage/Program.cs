using System;
using System.IO;
using AsobiStage.Model;
using AsobiStage.cls;
using AsobiStage.Interface;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.CommandLine;
using System.CommandLine.Invocation;
using System.Buffers.Text;

namespace AsobiStage
{
    class Program
    {
        static async Task Main(string[] args)
        {

            var rootCommand = new RootCommand();

            var modeOption = new Option<string>(
                "--mode",
                description: "バッチの動作モード。har, ps1, asobi, asobi_m3u8 のいずれかで指定してください。"
            );
            modeOption.IsRequired = true;
            rootCommand.AddOption(modeOption);

            var inputFileOption = new Option<FileInfo>(
                new string[] { "--input", "-i" },
                description: "入力ファイルパス。動作モードに応じて、har ps1 m3u8 のいずれかを指定してください。"
            ).ExistingOnly();
            inputFileOption.IsRequired = true;
            rootCommand.AddOption(inputFileOption);

            var destFolderOption = new Option<DirectoryInfo>(
                new string[] { "--dest", "-d"},
                description: "出力先フォルダパス。"
            );
            destFolderOption.IsRequired = true;
            rootCommand.AddOption(destFolderOption);

            var aes128PathOption = new Option<FileInfo>(
                new string[] { "--aes128key", "-k" },
                description: "ファイル復号化に使用するAES128キーファイル。動作モードが asobi asobi_m3u8 の場合に必要です。"
            ).ExistingOnly();
            rootCommand.AddOption(aes128PathOption);

            var baseUrlOption = new Option<string>(
                "--baseurl",
                description: "m3u8ファイルのダウンロード元URL。動作モードが asobi_m3u8 の場合に必要です。"
            );
            rootCommand.AddOption(baseUrlOption);

            var downloadDelayOption = new Option<int>(
                "--delay",
                () => 1000,
                description: "ファイルダウンロード処理間のディレイ長さ(ms)。既定値は1000msです。");
            rootCommand.AddOption(downloadDelayOption);

            rootCommand.SetHandler(MainProcess, modeOption, inputFileOption, destFolderOption, aes128PathOption, baseUrlOption, downloadDelayOption);

            await rootCommand.InvokeAsync(args);
        }

        public static async Task<int> MainProcess(string mode, FileInfo inputFile,DirectoryInfo destFolder,FileInfo aes128Path,string baseUrl,int downloadDelay)
        {
            Console.WriteLine($"mode: {mode}");
            Console.WriteLine($"inputFile: {inputFile}");
            Console.WriteLine($"DestFolder: {destFolder}");
            Console.WriteLine($"aes128Path: {aes128Path}");
            Console.WriteLine($"baseUrl: {baseUrl}");
            Console.WriteLine($"downloadDelay: {downloadDelay}");

            //検索条件を設定する
            var conditionList = new List<string> { ".ts" };
            ISearchCondition searchCondition = new SearchCondition(conditionList);

            switch (mode)
            {
                case "har":
                    //対象のharファイルを文字列として読み取る
                    using (var sr = new StreamReader(inputFile.FullName))
                    {
                        var fileStr = sr.ReadToEnd();

                        //読み取ったファイルをデシリアライズする
                        var harDeserializer = new HarDeserializer(fileStr);
                        var harDeserialized = harDeserializer.Deserialize();

                        //読み取ったデータを保存する
                        IGetMediaFile mediaGetter = new GetMediaFileFromHar(harDeserialized, destFolder.FullName);
                        mediaGetter.SaveVideo(searchCondition);

                    }
                    break;
                case "ps1":
                    using (var sr = new StreamReader(inputFile.FullName))
                    {
                        var fileStr = sr.ReadToEnd();


                        //読み取った文字列を解析する
                        IGetMediaFile psGetter = new GetMediaFileFromPS(fileStr, destFolder.FullName);
                        //ファイルを取得する
                        psGetter.SaveFile(searchCondition);


                    }
                    break;
                case "asobi":
                    using (var sr = new StreamReader(inputFile.FullName))
                    {
                        var fileStr = sr.ReadToEnd();

                        //読み取ったファイルをデシリアライズする
                        var harDeserializer = new HarDeserializer(fileStr);
                        var harDeserialized = harDeserializer.Deserialize();

                        var asobi = new GetMediaFileFromHarAsobi(aes128Path.FullName, harDeserialized, destFolder.FullName);

                        //ファイルを取得する
                        asobi.SaveVideo(searchCondition);
                    }
                    break;
                case "asobi_m3u8":
                    var isError = false;
                    if(baseUrl == null)
                    {
                        isError = true;
                        ConsoleExtension.WriteLineError("baseUrlが指定されていません。");
                    }
                    if (aes128Path == null)
                    {
                        isError = true;
                        ConsoleExtension.WriteLineError("aes128keyが指定されていません。");
                    }
                    if (isError)
                    {
                        return 1;
                    }

                    if(baseUrl.EndsWith("/") == false)
                    {
                        Console.WriteLine("baseUrlの末尾に/を追加します。");
                        baseUrl += "/";
                    }

                    var asobim3u8 = new GetMediaFileFromm3u8Asobi(aes128Path.FullName, inputFile.FullName, baseUrl, destFolder.FullName,downloadDelay);
                    await asobim3u8.SaveVideo();

                    break;
                default:
                    Console.WriteLine("引数が正しくありません。");
                    Console.WriteLine("第一引数には適切なモードを指定してください。");
                    break;
            }

            return 0;
        }
    }
}
