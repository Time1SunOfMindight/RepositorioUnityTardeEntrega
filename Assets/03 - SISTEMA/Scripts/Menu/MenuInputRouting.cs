using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

// UI actions must remain independent of PlayerInput's gameplay action map.
public static class MenuInputRouting
{
 static readonly HashSet<InputSystemUIInputModule> configured=new HashSet<InputSystemUIInputModule>();
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]static void Reset(){configured.Clear();}
 public static EventSystem Ensure(){
  var system=EventSystem.current;
  if(!system)system=Object.FindAnyObjectByType<EventSystem>();
  if(!system)system=new GameObject("EventSystem / menus").AddComponent<EventSystem>();
  system.enabled=true;system.sendNavigationEvents=true;
  var module=system.GetComponent<InputSystemUIInputModule>();
  if(!module)module=system.gameObject.AddComponent<InputSystemUIInputModule>();
  if(configured.Add(module))module.AssignDefaultActions();
  foreach(var other in system.GetComponents<BaseInputModule>())if(other!=module)other.enabled=false;
  module.enabled=true;
  return system;
 }
}

