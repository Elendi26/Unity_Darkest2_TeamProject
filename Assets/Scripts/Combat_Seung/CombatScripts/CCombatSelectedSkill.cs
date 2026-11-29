using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Timeline;
using static UnityEngine.GraphicsBuffer;

public class CCombatSelectedSkill : MonoBehaviour
{
    [Header("CCombatCurrentTurn 스크립트 참조")]
    [SerializeField] private CCombatCurrentTurn _currentTurn;

    // 원래 전체 8개를 한번에 리스트로 놨었는데, 팀원 / 적으로 나눠서 재구성함.
    [Header("아군 랭크 4개")]
    [SerializeField] private CCombatRank[] _teamRanks;
    [Header("아군 랭크 사이 + 아이콘")]
    [SerializeField] private GameObject[] _teamPlusIcons;

    [Header("적군 랭크 4개")]
    [SerializeField] private CCombatRank[] _enemyRanks;
    [Header("적군 랭크 사이 + 아이콘")]
    [SerializeField] private GameObject[] _enemyPlusIcons;

    [Header("연출용 거리 비율")]
    [SerializeField] private float disValue = 0.5f;

    [Header("연출용 스케일 확대 비율")]
    [SerializeField] private float sclValue = 1.5f;

    private CEntityRuntimeData _entity;
    private CSkillDataSO _skillData;
    private CEntityAnimation _animation;

    private void Awake()
    {
        OffIndicator();

        _currentTurn.StateReset();
    }

    public void InputSelectedSkill(CEntityRuntimeData entity, ICombatData combatData, CEntityAnimation animation)
    {
        Debug.Log("영웅 스킬 사용");

        if (combatData is CSkillDataSO skillData)
        {
            _entity = entity;
            _skillData = skillData;
            _animation = animation;

            CheckTarget();
        }

        else
        {
            Debug.Log("CombatSelectedSkill/InputSelectedSkill : 스킬 데이터가 비었습니다");

            return;
        }
    }

    public void InputSelectedSkill(CEntityRuntimeData entity, ICombatData combatData, CEntityAnimation animation, CEntityRuntimeData target)
    {
        Debug.Log("적 스킬 사용");

        if (combatData is CSkillDataSO skillData)
        {
            _entity = entity;
            _skillData = skillData;
            _animation = animation;

            // 리스트로 한번 감싸서 전달 -> 타겟 자체를 범위공격 대비하여 리스트로 관리하게 만듬
            List<CEntityRuntimeData> targets = new List<CEntityRuntimeData>();
            if(target != null)
            {
                targets.Add(target);
            }

            SkillExcute(targets);

        }

        else
        {
            Debug.Log("CombatSelectedSkill/InputSelectedSkill : 스킬 데이터가 비었습니다");

            return;
        }
    }

    /// <summary>
    /// 이동을 눌렀을 때
    /// </summary>
    /// <param name="mover"></param>
    public void InputMoveSlot(CEntityRuntimeData mover)
    {
        // 인디케이터 다 끄고
        OffIndicator();

        _entity = mover;

        // 현재 랭크를 정수로 가져오기
        int currentRank = (int)mover.GetRank();

        int moveMask = ((((int)currentRank << 1) | ((int)currentRank >> 1)) & 15) & ~(int)currentRank;

        if (_currentTurn.SelectType == ECombatSelectType.Move)
        {
            for (int i = 0; i < _teamRanks.Length; i++)
            {
                bool canMoveRank = (moveMask & (1 << i)) != 0 && _teamRanks[i].GetEntityRuntimeData() != null;

                if (canMoveRank)
                {
                    _teamRanks[i].SetTargetRank();

                }

            }
        }

    }

    private void CheckTarget()
    {
        CPrint.Log("스킬의 대상을 선택하세요");

        int targetBitmask = _skillData.GetTargetBitmask();

        for(int i = 0; i < _teamRanks.Length;  i++)
        {
            if(_teamRanks[i] != null)
            {
                _teamRanks[i].CheckTargetRank(targetBitmask, _skillData.Type);
            }

        }

        for(int j = 0;  j < _enemyRanks.Length; j++)
        {
            if (_enemyRanks[j] != null)
            {
                _enemyRanks[j].CheckTargetRank(targetBitmask, _skillData.Type);
            }

        }

        for(int k = 0; k < 3; k++)
        {
            _teamPlusIcons[k].SetActive(_skillData.AOE && _teamRanks[k].Targetable && _teamRanks[k + 1].Targetable);
            _enemyPlusIcons[k].SetActive(_skillData.AOE && _enemyRanks[k].Targetable && _enemyRanks[k + 1].Targetable);

        }

    }

    public void InputTargetData(ICombatData combatData)
    {
        if (combatData is CEntityRuntimeData target )
        {
            if(_currentTurn.SelectType != ECombatSelectType.Move)
            {
                if (!target.IsDead() || target.IsCorpse)
                {
                    for (int i = 0; i < _teamRanks.Length; i++)
                    {
                        if (
                            _teamRanks[i] != null && _teamRanks[i].Targetable == true && _teamRanks[i].GetEntityRuntimeData() == target ||
                            _enemyRanks[i] != null && _enemyRanks[i].Targetable == true && _enemyRanks[i].GetEntityRuntimeData() == target
                            )
                        {
                            SkillExcute(target);

                            OffIndicator();

                            _currentTurn.StateReset();

                            return;
                        }

                    }
                }
                
            }

            // 이동버튼 눌렀을 경우
            else if(_currentTurn.SelectType == ECombatSelectType.Move)
            {
                CPrint.Log("이동할 랭크의 영웅을 선택하세요");

                CCombatRank fromRank = null;

                for (int i = 0; i < _teamRanks.Length; i++)
                {
                    if( _teamRanks[i] != null && _teamRanks[i].Targetable == true && _teamRanks[i].GetEntityRuntimeData() == target)
                    {

                        CCombatRank toRank = _teamRanks[i];

                        for(int j = 0; j < _teamRanks.Length; j++)
                        {
                            if(_teamRanks[j].GetEntityRuntimeData() == _entity)
                            {
                                fromRank = _teamRanks[j];

                                break;
                            }
                        }

                        if( fromRank == null)
                        {
                            return;
                        }

                        ERank tempRank = _entity.GetRank();
                        
                        _entity.ChangeRank(target.GetRank());

                        target.ChangeRank(tempRank);
                        fromRank.InputEntityData(target);
                        toRank.InputEntityData(_entity);

                        Transform moverTransform = fromRank.EntityTransform;
                        Transform targetTransform = toRank.EntityTransform;

                        if (moverTransform != null && targetTransform != null)
                        {
                            Vector3 tempPos = moverTransform.position;
                            moverTransform.position = targetTransform.position;
                            targetTransform.position = tempPos;
                        }

                        fromRank.InputEntityTransform(targetTransform);
                        toRank.InputEntityTransform(moverTransform);

                        OffIndicator();

                        _currentTurn.StateReset();

                        CCombatManager.Instance.TurnOver();

                        return;
                    }
                }
            }

        }
    }

    public void InputEveryTargetData()
    {
        List<CEntityRuntimeData> targets = new List<CEntityRuntimeData>();

        for (int i = 0; i < _teamRanks.Length; i++)
        {
            if (_teamRanks[i].Targetable && _teamRanks[i] != null)
            {
                CEntityRuntimeData entity = _teamRanks[i].GetEntityRuntimeData();

                if (entity != null && (!entity.IsDead() || entity.IsCorpse))
                {                
                    targets.Add(entity);
                }

            }
        }

        for (int j = 0; j < _enemyRanks.Length; j++)
        {
            if (_enemyRanks[j] != null && _enemyRanks[j].Targetable)
            {
                CEntityRuntimeData entity = _enemyRanks[j].GetEntityRuntimeData();

                if (entity != null && (!entity.IsDead() || entity.IsCorpse))
                {
                    targets.Add(entity);
                }
            }
        }

        OffIndicator();

        _currentTurn.StateReset();

        SkillExcute(targets);

        //CCombatManager.Instance.TurnOver();
    }


    private bool CheckHit(CEntityRuntimeData target)
    {
        float hit = 100f;

        if (_entity._tokenStatus.CheckToken(ETokenBitMask.Blind))
        {
            hit *= 0.5f;
        }

        if (target._tokenStatus.CheckToken(ETokenBitMask.Dodge))
        {
            hit *= 0.5f;
        }

        if (target._tokenStatus.CheckToken(ETokenBitMask.DodgeE))
        {
            hit *= 0.25f;
        }

        float rand = Random.Range(0, 100f);

        if (rand <= hit)
        {
            return true;
        }

        else
        {
            return false;
        }
    }

    private bool CheckCritical(CEntityRuntimeData target)
    {
        if (_entity._tokenStatus.CheckToken(ETokenBitMask.Crit))
        {
            return true;
        }

        float ciritcal = (_skillData.Critical) + _entity.GetStat(EEntityStat.ExtraCritical);

        float rand = Random.Range(0, 100);

        if (rand <= ciritcal)
        {
            return true;
        }

        else
        {
            return false;
        }
    }

    private void SkillExcute(CEntityRuntimeData target)
    {
        //Coroutine coroutine = StartCoroutine(UseSkillCoroutine(target));
      
        //_animation.IdleAnimate();

        //CCombatManager.Instance.TurnOver();

        // 모든 타겟의 대상 (1명 이상)을 모두 List로 관리하기 위해서 한명이어도 List로 넣을 수 있게 수정 후 위임했습니다.

        List<CEntityRuntimeData> targets = new List<CEntityRuntimeData>();
        if(target != null)
        {
            targets.Add(target);
        }

        SkillExcute(targets);
    }

    private void SkillExcute(List<CEntityRuntimeData> targets)
    {
        //Coroutine[] coroutines = new Coroutine[targets.Count];

        //for (int i = 0; i < targets.Count; i++)
        //{
        //    coroutines[i] = StartCoroutine(UseSkillCoroutine (targets[i]));
        //}

        //for (int i = 0; i < targets.Count; i++)
        //{
        //    StopCoroutine(coroutines[i]);

        //    _animation.IdleAnimate(targets[i].GetAnimator());
        //}

        //CCombatManager.Instance.TurnOver();

        // 간단하게 코루틴만 실행시키게 했습니다.

        StartCoroutine(UseSkillCoroutine(targets));


    }

    private IEnumerator UseSkillCoroutine(List<CEntityRuntimeData> targets)
    {
        Vector3 userOriginPos = _entity.transform.position;
        Vector3 userOriginScl = _entity.transform.localScale;

        Coroutine animationA = StartCoroutine(_animation.UseSkillAnimationCoroutine(_entity.transform, userOriginPos, userOriginScl, disValue, sclValue));

        List<Coroutine> targetAnimations = new List<Coroutine>();

        if (targets != null)
        {
            for (int i = 0; i< targets.Count; i++)
            {
                CEntityRuntimeData target = targets[i];

                if(target == null)
                {
                    continue;
                }

                Vector3 targetOriginPos = (target == _entity) ? userOriginPos : target.transform.position;
                Vector3 targetOriginScl = (target == _entity) ? userOriginScl : target.transform.localScale;

                bool critical = CheckCritical(target);
                bool hit = CheckHit(target);

                _skillData.UseSKill(_entity, target, critical, hit);

                // 여기 앞이나 뒤에 연출 코드를 넣으시면 됩니다
                if (!hit)
                {
                    target.ShowDamageTextUI(0f);
                }

                Coroutine targetAnimation = hit ? StartCoroutine(_animation.HitAnimationCoroutine(target.GetAnimator(), target.transform, targetOriginPos, targetOriginScl, disValue, sclValue, _skillData.UseSkillDelay, _skillData.AfterSkillDelay)) : StartCoroutine(_animation.DodgeAnimationCoroutine(target.GetAnimator(), target.transform, targetOriginPos, targetOriginScl, disValue, sclValue, _skillData.UseSkillDelay, _skillData.AfterSkillDelay));

                targetAnimations.Add(targetAnimation);
            }


        }

        // 애니메이션 끝날 때 까지 대기
        yield return animationA;

        for(int i = 0; i < targetAnimations.Count; i++)
        {
            if (targetAnimations[i] != null)
            {
                yield return targetAnimations[i];
            }
        }

        CCombatManager.Instance.TurnOver();

    }
    
    private void OffIndicator()
    {
        if(_teamRanks != null)
        {
            for(int i = 0; i < _teamRanks.Length; i++)
            {
                _teamRanks[i].ResetTargetRank();
            }
        }

        if(_enemyRanks != null)
        {
            for(int i = 0; i < _enemyRanks.Length; i++)
            {
                _enemyRanks[i].ResetTargetRank();
            }
        }

        if (_teamPlusIcons != null)
        {
            for (int i = 0; i < _teamPlusIcons.Length; i++)
            {
                _teamPlusIcons[i].SetActive(false);
            }
        }

        if (_enemyPlusIcons != null)
        {
            for (int i = 0; i < _enemyPlusIcons.Length; i++)
            {
                _enemyPlusIcons[i].SetActive(false);
            }
        }

    }

}
