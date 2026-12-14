using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
[InitializeOnLoad]
public static class BuildLocomotionTransitions
{
 const string Marker="Logs/BuildLocomotionTransitions.done";
 const string Path="Assets/02 - CENARIOS/Player/Animacoes/Player com esquiva.controller";
 static double ready;
 static BuildLocomotionTransitions(){ready=EditorApplication.timeSinceStartup+2;EditorApplication.update+=Poll;}
 static void Poll(){if(!Directory.Exists("C:/Users/49958944898/Documents/Codex/2026-10-19/ta/outputs/Backup-esquiva")||File.Exists(Marker)){EditorApplication.update-=Poll;return;}if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.timeSinceStartup<ready)return;if(EditorApplication.isPlaying){EditorApplication.isPlaying=false;return;}if(EditorApplication.isPlayingOrWillChangePlaymode)return;EditorApplication.update-=Poll;try{Run();File.WriteAllText(Marker,"OK");}catch(Exception e){File.WriteAllText(Marker,e.ToString());Debug.LogException(e);}}
 static void Run(){File.Copy(Path,"C:/Users/49958944898/Documents/Codex/2026-10-19/ta/outputs/Backup-esquiva/Animator-antes-run-walk-idle.controller",true);var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(Path);var machine=controller.layers[0].stateMachine;var locomotion=machine.states.Single(s=>s.state.name=="Idle Walk Run Blend").state;
 if(!controller.parameters.Any(p=>p.name=="LocomotionTransitionSpeed"))controller.AddParameter("LocomotionTransitionSpeed",AnimatorControllerParameterType.Float);
 int row=0;foreach(var name in new[]{"Corrida para caminhada","Caminhada para parado"}){
 var state=machine.states.Select(s=>s.state).FirstOrDefault(s=>s.name==name)??machine.AddState(name,new Vector3(-250,300+row++*90));
 var tree=UnityEngine.Object.Instantiate((BlendTree)locomotion.motion);tree.name=name+" / passos";tree.blendParameter="LocomotionTransitionSpeed";AssetDatabase.AddObjectToAsset(tree,controller);state.motion=tree;state.tag="LocomotionTransition";state.iKOnFeet=true;state.writeDefaultValues=true;state.speedParameterActive=false;state.speed=1;
 foreach(var transition in state.transitions.ToArray())state.RemoveTransition(transition);
 foreach(var original in locomotion.transitions){AnimatorStateTransition transition;if(original.isExit)transition=state.AddExitTransition();else if(original.destinationState)transition=state.AddTransition(original.destinationState);else continue;EditorUtility.CopySerialized(original,transition);}
 EditorUtility.SetDirty(state);EditorUtility.SetDirty(tree);
 }
 EditorUtility.SetDirty(controller);AssetDatabase.SaveAssets();}
}
