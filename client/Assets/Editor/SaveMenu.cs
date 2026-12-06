using System.IO;
using Rpg.Save;
using UnityEditor;
using UnityEngine;

namespace Rpg.EditorTools
{
    /// <summary>개발용 저장 데이터 메뉴: [RPG > 저장 데이터 ...]</summary>
    public static class SaveMenu
    {
        [MenuItem("RPG/저장 데이터 지우기 (Lv 1부터)")]
        static void DeleteSave()
        {
            if (Application.isPlaying)
            {
                EditorUtility.DisplayDialog("저장 데이터", "플레이를 멈춘 뒤에 지워 주세요. (플레이 중엔 멈출 때 다시 저장됩니다)", "확인");
                return;
            }
            if (!EditorUtility.DisplayDialog("저장 데이터", "레벨·경험치·처치 수를 지우고 처음부터 시작할까요?", "지우기", "취소")) return;
            SaveStore.Delete();
            Debug.Log("[Save] 저장 데이터를 지웠습니다: " + SaveStore.FilePath);
        }

        [MenuItem("RPG/저장 폴더 열기")]
        static void OpenFolder()
        {
            var dir = Path.GetDirectoryName(SaveStore.FilePath);
            Directory.CreateDirectory(dir);
            EditorUtility.RevealInFinder(File.Exists(SaveStore.FilePath) ? SaveStore.FilePath : dir);
        }
    }
}
