using System;
using System.Collections.Generic;
using System.Text;

namespace AsobiStage.Interface
{
    /// <summary>
    /// 各種リクエストからファイルを取得するクラスが実装するインターフェース。
    /// </summary>
    interface IGetMediaFile
    {
        public void SaveFile(ISearchCondition searchCondition);
        void SaveVideo(ISearchCondition searchCondition);
    }
}
