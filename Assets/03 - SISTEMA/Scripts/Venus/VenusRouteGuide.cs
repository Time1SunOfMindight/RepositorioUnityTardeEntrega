using UnityEngine;
public sealed class VenusRouteGuide : MonoBehaviour {
 public GameObject[] routes;public Light[] destinationLights;public TMPro.TMP_Text sign;int previous=-1;
 public void Refresh(){if(sign)sign.gameObject.SetActive(false);int stage=VenusJourneyState.Stage;if(previous==stage)return;previous=stage;if(routes!=null)foreach(var route in routes)if(route)route.SetActive(false);if(destinationLights!=null)foreach(var lamp in destinationLights)if(lamp)lamp.enabled=false;if(sign)sign.text=new[]{"MINA\nProcure a tocha perto da vagoneta","FORTALEZA\nUse a tocha e encontre a chave branca","LABORATORIO\nUse a chave branca na fechadura","USINA\nO proximo destino"}[stage];}
 void Update(){Refresh();}
}

