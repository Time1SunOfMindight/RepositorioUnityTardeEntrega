#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
// Register the real final scene when its author imports it; no placeholder battle is substituted.
public sealed class CampaignBossRegistration26:AssetPostprocessor
{
 [InitializeOnLoadMethod]static void Init(){EditorApplication.delayCall+=Register;}
 static void OnPostprocessAllAssets(string[] imported,string[] deleted,string[] moved,string[] from){if(imported.Concat(moved).Any(p=>p.EndsWith("/LevelBossFight.unity")))EditorApplication.delayCall+=Register;}
 public static void Register(){var path=AssetDatabase.FindAssets("LevelBossFight t:Scene",new[]{"Assets"}).Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(p=>p.EndsWith("/LevelBossFight.unity"));if(path==null)return;var scenes=EditorBuildSettings.scenes.ToList();var existing=scenes.FirstOrDefault(s=>s.path==path);if(existing!=null){if(existing.enabled)return;existing.enabled=true;}else scenes.Add(new EditorBuildSettingsScene(path,true));EditorBuildSettings.scenes=scenes.ToArray();}
}
#endif
