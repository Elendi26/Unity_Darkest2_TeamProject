using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

/*
선택 시 antic 호출 -> idle 호출 (스킬 선택 후 대기 상태 애니메이션) 이후 스킬 사용 -> 복귀 애니메이션 -> idle

피격 시 피격 애니메이션 hit reaction -> hit recovery
*/

public class CEntityAnimation : MonoBehaviour
{
    private Animator _animator;
    private string _skillName;
    private ESkillType _skillType;
    private float _useSkillDelay; // 스킬 애니메이션 딜레이
    private float _afterSkillDelay; // 스킬 종료 후 복귀 딜레이

    public void InputAnimationData(Animator animator, CSkillDataSO skillData)
    {
        _animator = animator;
        _skillName = skillData.SkillName;
        _skillType = skillData.Type;
        _useSkillDelay = skillData.UseSkillDelay;
        _afterSkillDelay = skillData.AfterSkillDelay;
    }

    public void AnticAnimation()
    {
        switch (_skillType)
        {
            case ESkillType.Melee:

                _animator.SetTrigger("Antic_Melee");

                break;

            case ESkillType.Ranged:

                _animator.SetTrigger("Antic_Ranged");

                break;

            case ESkillType.Buff:

                _animator.SetTrigger("Antic_Buff");

                break;

            case ESkillType.Heal:

                _animator.SetTrigger("Antic_Buff");

                break;

            default:

                break;
        }
    }

    public IEnumerator UseSkillAnimationCoroutine(Transform userTransform, Vector3 userPos, Vector3 userScl, float disValue, float sclValue)
    {
        Debug.Log("스킬 애니메이션 발동");

        Vector3 expandPos = userPos;
        Vector3 expandScl = userScl;

        if (userTransform != null && Camera.main != null)
        {
            Vector3 camDir = (Camera.main.transform.position - userPos).normalized;
            expandPos = userPos + (camDir * disValue);
            expandScl = userScl * sclValue;

            userTransform.position = expandPos;
            userTransform.localScale = expandScl;
        }


        _animator.SetTrigger("UseSkill");

        yield return new WaitForSeconds(_useSkillDelay);

        _animator.SetTrigger($"Skill_Recovery");

        userTransform.position = userPos;
        userTransform.localScale = userScl;

        yield return new WaitForSeconds(_afterSkillDelay);


        IdleAnimate();
    }

    public IEnumerator HitAnimationCoroutine
        (   Animator target,
            Transform targetTransform,
            Vector3 targetPos,
            Vector3 targetScl,
            float disValue,
            float sclValue,
            float useDelay,
            float afterDelay
        )
    {
        if(target == null)
        {
            yield break;
        }

        Vector3 expandPos = targetPos;
        Vector3 expandScl = targetScl;

        if(targetTransform != null && Camera.main != null)
        {
            Vector3 camDir = (Camera.main.transform.position - targetPos).normalized;
            expandPos = targetPos + (camDir * disValue);
            expandScl = targetScl * sclValue;

            targetTransform.position = expandPos;
            targetTransform.localScale = expandScl;
        }


        target.SetTrigger("Hit");

        yield return new WaitForSeconds(useDelay);

        if (target == null)
        {
            yield break;
        }

        target.SetTrigger($"Hit_Recovery");

        targetTransform.position = targetPos;
        targetTransform.localScale = targetScl;

        yield return new WaitForSeconds(_afterSkillDelay);



        if (target == null)
        {
            yield break;
        }

        IdleAnimate(target);
    }

    public IEnumerator DodgeAnimationCoroutine
        (   Animator target,
            Transform targetTransform,
            Vector3 targetPos,
            Vector3 targetScl,
            float disValue,
            float sclValue,
            float useDelay,
            float afterDelay
        )
    {
        if (target == null)
        {
            yield break;
        }

        Vector3 expandPos = targetPos;
        Vector3 expandScl = targetScl;

        target.SetTrigger("Dodge");

        yield return new WaitForSeconds(useDelay);

        if (target == null)
        {
            yield break;
        }

        target.SetTrigger($"Dodge_Recovery");

        targetTransform.position = targetPos;
        targetTransform.localScale = targetScl;

        yield return new WaitForSeconds(_afterSkillDelay);


        if (target == null)
        {
            yield break;
        }

        IdleAnimate(target);

    }

    public void MoveAnimation()
    {
        _animator.SetTrigger("Move");
    }

    public void IdleAnimate()
    {
        _animator.SetTrigger("Idle");
    }

    public void IdleAnimate(Animator target)
    {
        if (target == null)
        {
            return;
        }

        target.SetTrigger("Idle");
    }
}
