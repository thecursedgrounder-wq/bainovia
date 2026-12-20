using UnityEditor.SceneManagement;
using UnityEngine;
using System.Linq;
public static class CheckCharacterMotion
{
    public static void Sample()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/BainoviaPrototype.unity");
        var player = Object.FindFirstObjectByType<BainoviaCharacterController>();
        player.werebearModel.SetActive(true);
        SampleState(player.werebearModel.GetComponentInChildren<Animator>(), "Locomotion", true);
        SampleState(GameObject.Find("Spiks Champion").GetComponent<EnemyAI>().animator, "Run", false);
        SampleState(GameObject.Find("Spiks Champion").GetComponent<EnemyAI>().animator, "Attack", false);
    }
    static void SampleState(Animator animator, string state, bool useSpeed)
    {
        animator.Rebind();
        if (useSpeed) animator.SetFloat("Speed", 1);
        else animator.SetBool("IsRunning", true);
        animator.Play(state, 0, 0);
        animator.Update(0);
        var bones = animator.GetComponentInChildren<SkinnedMeshRenderer>().bones;
        var initial = bones.Select(b => b.localRotation).ToArray();
        animator.Update(0.13f);
        int count = bones.Where((b,i) => Quaternion.Angle(initial[i], b.localRotation) > 0.5f).Count();
        Debug.Log("Motion sample " + animator.runtimeAnimatorController.name + " " + state + " moved bones " + count + "/" + bones.Length);
    }
}
