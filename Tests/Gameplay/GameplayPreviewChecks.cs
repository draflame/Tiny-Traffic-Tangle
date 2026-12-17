using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using TTT.Level;
using TTT.Presentation;
public static class GameplayPreviewChecks
{
 public static object Run()
 {
  if(EditorApplication.isPlaying)throw new Exception("Edit Mode only.");
  var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();if(scene.path!="Assets/Scenes/Gameplay_Scene.unity")throw new Exception("Open Gameplay first.");
  var checks=0;void Check(bool yes,string text){if(!yes)throw new Exception(text);checks++;}
  var generator=UnityEngine.Object.FindFirstObjectByType<BoardGenerator>();var board=UnityEngine.Object.FindFirstObjectByType<TTT.Gameplay.BoardInteractionController>();var setup=generator.GetComponent<LevelSetup>();var queue=board.QueueView;
  generator.Generate();
  // Simulate pre-refactor previews where the serialized generated-root link was missing.
  foreach(var owner in new UnityEngine.Object[]{generator,queue})
  {var so=new SerializedObject(owner);so.FindProperty("generatedRoot").objectReferenceValue=null;so.ApplyModifiedPropertiesWithoutUndo();}
  generator.Generate();generator.Generate();
  Check(setup.BoardRoot.Cast<Transform>().Count(t=>t.name=="GeneratedBoard")==1,"Duplicate board previews");
  Check(queue.transform.Cast<Transform>().Count(t=>t.name=="GeneratedQueue")==1,"Duplicate queue previews");
  var expected=generator.GeneratedRoot.GetComponentsInChildren<CarView>(true).Length;
  Check(expected==setup.Level.Cars.Count,"Wrong preview car count");
  foreach(var component in new Component[]{generator,queue,UnityEngine.Object.FindFirstObjectByType<EnvironmentView>()})EditorPreviewPersistence.Record(component);
  EditorSceneManager.SaveScene(scene);
  EditorSceneManager.OpenScene("Assets/Scenes/Menu_Scene.unity");EditorSceneManager.OpenScene("Assets/Scenes/Gameplay_Scene.unity");
  generator=UnityEngine.Object.FindFirstObjectByType<BoardGenerator>();setup=generator.GetComponent<LevelSetup>();board=UnityEngine.Object.FindFirstObjectByType<TTT.Gameplay.BoardInteractionController>();queue=board.QueueView;
  Check(generator.GeneratedRoot!=null,"Board preview link did not persist");
  Check(new SerializedObject(queue).FindProperty("generatedRoot").objectReferenceValue!=null,"Queue preview link did not persist");
  Check(UnityEngine.Object.FindFirstObjectByType<EnvironmentView>().GeneratedRoot!=null,"Environment preview link did not persist");
  Check(generator.GeneratedRoot.GetComponentsInChildren<CarView>(true).Length==expected,"Reload changed preview");
  Check(PrefabUtility.IsPartOfPrefabInstance(generator),"Scene systems disconnected from prefab");
  Debug.Log("TTT Gameplay preview checks passed: "+checks);
  return new{checks,previewSaved=true,noDuplicates=true};
 }
}
