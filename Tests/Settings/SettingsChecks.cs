using System;
using System.IO;
using TTT.Settings;
using TTT.Persistence;
using UnityEngine;
public static class SettingsChecks
{
 sealed class Store:IAudioSettingsStore
 {
  public AudioSettingsData Data=AudioSettingsData.Default;public int Writes;public bool Fail;
  public AudioSettingsData Load()=>Data;
  public void Save(AudioSettingsData data){if(Fail)throw new IOException("Injected settings save failure");Data=data;Writes++;}
 }
 public static object Run()
 {
  void Check(bool yes,string message){if(!yes)throw new Exception(message);}
  var count=0;var store=new Store();var service=new AudioSettingsService(store);var events=0;service.Changed+=()=>events++;
  Check(service.Current.MusicEnabled&&service.Current.SoundEnabled&&service.Current.MasterVolume==1,"Defaults");count++;
  service.SetMusicEnabled(false);Check(!service.Current.MusicEnabled&&service.Current.SoundEnabled&&events==1,"Independent music mute");count++;
  service.SetSoundEnabled(false);service.SetMasterVolume(.4f);Check(!service.Current.SoundEnabled&&service.Current.MasterVolume==.4f,"Volume/mute");count++;
  var reload=new AudioSettingsService(store);Check(!reload.Current.SoundEnabled&&!reload.Current.MusicEnabled&&reload.Current.MasterVolume==.4f,"Reload");count++;
  var previous=store.Writes;service.SetMasterVolume(.4f);Check(store.Writes==previous,"No duplicate writes");count++;
  service.SetMasterVolume(9);Check(service.Current.MasterVolume==1,"Upper clamp");service.SetMasterVolume(-9);Check(service.Current.MasterVolume==0,"Lower clamp");count++;
  service.SetMasterVolume(float.NaN);Check(service.Current.MasterVolume==1,"NaN");service.SetMasterVolume(float.NegativeInfinity);Check(service.Current.MasterVolume==1,"Infinity");count++;
  store.Fail=true;try{service.SetSoundEnabled(true);throw new Exception("Failure not raised");}catch(IOException){}
  Check(!service.Current.SoundEnabled,"Failed save changed runtime");count++;
  var prefix="TTT.Settings.Tests."+Guid.NewGuid().ToString("N")+".";
  try
  {
   var prefs=new PlayerPrefsAudioSettingsStore(prefix);var fresh=new AudioSettingsService(prefs);
   Check(fresh.Current.MasterVolume==1&&fresh.Current.MusicEnabled&&fresh.Current.SoundEnabled,"Prefs defaults");count++;
   fresh.SetMusicEnabled(false);fresh.SetMasterVolume(0);
   var loaded=new AudioSettingsService(new PlayerPrefsAudioSettingsStore(prefix));
   Check(!loaded.Current.MusicEnabled&&loaded.Current.SoundEnabled&&loaded.Current.MasterVolume==0,"Prefs persistent zero");count++;
   PlayerPrefs.SetFloat(prefix+"Volume",float.NaN);Check(new AudioSettingsService(prefs).Current.MasterVolume==1,"Corrupt persisted volume");count++;
  }
  finally{foreach(var key in new[]{"Music","Sound","Volume"})PlayerPrefs.DeleteKey(prefix+key);PlayerPrefs.Save();}
  Debug.Log("TTT Settings checks passed: "+count);
  return new{checks=count,realSettingsUntouched=true};
 }
}

