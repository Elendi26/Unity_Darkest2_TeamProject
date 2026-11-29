using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using System;
using System.ComponentModel;

public enum ECombatSelectType
{
    None,
    Entity,
    Entities,
    Move
}

public class CCombatCurrentTurn : MonoBehaviour
{
    private CEntityRuntimeData _entity;
    private CEntityAnimation _entityAnimation;

    [SerializeField] private CCombatSelectedSkill _seletedSkill;
    [SerializeField] private CombatSkillbar_UI _combatSkillbar;
    
    private List<(EUsableSkillState, int, CSkillDataSO)> _skillData;

    private ECombatSelectType _selectType = ECombatSelectType.None;

    #region 프로퍼티
    public CEntityRuntimeData Entity => _entity;
    public ECombatSelectType SelectType => _selectType;
    public CCombatSelectedSkill SelectedSkill => _seletedSkill;

    #endregion

    // 내부 변수
    private bool _isExecutingEnemyTurn;

    // 이벤트

    // 현재 턴이 누구인지 이벤트를 보낸다.
    public event Action<CEntityRuntimeData> ChangedEntityTurn;

    private void OnEnable()
    {
        if(_combatSkillbar != null)
        {
            _combatSkillbar.OnSkillSelected += SkillSelect;
            _combatSkillbar.TurnPass += TurnPass;
        }
    }

    private void OnDisable()
    {
        if (_combatSkillbar != null)
        {
            _combatSkillbar.OnSkillSelected -= SkillSelect;
            _combatSkillbar.TurnPass -= TurnPass;
        }
    }

    public void InputCurrentTurnEntity(CEntityRuntimeData entity)
    {
        _entity = entity;

        if(_entity != null)
        {
            _entityAnimation = _entity.GetComponentInChildren<CEntityAnimation>();
        }

        CurrentTurnMechanism();
    }
    
    private void CurrentTurnMechanism()
    {
        if (_entity == null)
        {
            return;
        }

        // 모든 엔티티의 턴 시작시 이벤트를 호출하는 것으로 수정
        ChangedEntityTurn?.Invoke(_entity);

        if (_entity.IsHero())
        {
            CSoundManager.Instance?.PlaySfxOneShot("TurnHero");

            _combatSkillbar.ShowAndHideSkillbar(true);

            SetSkillData();

            _combatSkillbar.HeroTurnSkillDataSet(_skillData);

            
        }

        else
        {
            CSoundManager.Instance?.PlaySfxOneShot("TurnEnemy");


            _combatSkillbar.ShowAndHideSkillbar(false);

            CPrint.Log($"적 몬스터 턴 진입 {_entity.EntityName}");

            StartCoroutine(ExecuteEnemyTurn());

        }
    }

    public CEntityRuntimeData GetCurrentTurnEntityInfo()
    {
        return _entity;
    }

    public float GetCurrentTurnEntityInfo(EEntityStat status)
    {
        return _entity.GetStat(status);
    }

    private void SetSkillData()
    {
        _skillData = _entity._skillData.OutputSkillDataChecked(_entity.GetRank());
    }

    public List<(EUsableSkillState, int, CSkillDataSO)> GetCurrentTurnSkillData()
    {
        return _skillData;
    }

    public void SkillSelect(CombatSkillSlot_UI slot)
    {
        if( slot != null)
        {
            if(slot.SlotType == ESlotTypes.Skill)
            {
                InputSelectedSkillData(slot.SkillData);
            }
        
            if(slot.SlotType == ESlotTypes.Move)
            {
                InputSelectedMove(_entity);
            }
        }
    }

    public void InputSelectedSkillData(CSkillDataSO skillData)
    {
        if (skillData != null)
        {
            if (skillData.AOE)
            {
                _selectType = ECombatSelectType.Entities;
            }

            else
            {
                _selectType = ECombatSelectType.Entity;
            }

            _entityAnimation.InputAnimationData(_entity.GetAnimator(), skillData);

            _entityAnimation.AnticAnimation();

            _seletedSkill.InputSelectedSkill(_entity, skillData, _entityAnimation);
        }
    
    }

    public void InputSelectedMove(CEntityRuntimeData entity)
    {
        _selectType = ECombatSelectType.Move;

        _seletedSkill.InputMoveSlot(_entity);
    }


    public void StateReset()
    {
        _selectType = ECombatSelectType.None;
    }

    public void TurnPass()
    {
        if(_entity != null && _entity.IsHero())
        {
            StateReset();
            _entity.ModifyStat(EEntityStat.HP, -20f);
            _entity.ShowDamageTextUI(20f);

            if(_entity == null || _entity.IsDead() || _entity.IsCorpse)
            {
                return;
            }


            CCombatManager.Instance.TurnOver();

        }

    }


    // 코루틴으로 바꾸고, 행동 패턴전 딜레이를 준다.
    private IEnumerator ExecuteEnemyTurn()
    {
        if(_isExecutingEnemyTurn)
        {
            //return;
            yield break;
        }

        _isExecutingEnemyTurn = true;

        CCombatManager stateManager = CCombatManager.Instance;
        List<CEntityRuntimeData> combatEntities = stateManager != null ? stateManager.OnCombatEntities : null;
        CMonsterBrain brain = _entity != null ? _entity.MonsterBrain : null;

        if (brain == null || combatEntities == null || combatEntities.Count == 0)
        {
            _isExecutingEnemyTurn = false;
            CPrint.Log("턴 종료");
            stateManager?.TurnOver();
            yield break;
        }

        // 여기서부터 ai 반영
        // 여기서 한번 대기 추가 (1초)
        yield return new WaitForSeconds(1f);
        CMonsterBrainDecision decision = brain.Decide(_entity, combatEntities);

        // 사용 가능 스킬이 없거나 판단 실패 시 Pass -> 즉시 턴 종료
        if (
            decision == null ||
            decision.Decision == EBrainDecisionType.Pass ||
            decision.SelectedSkill == null ||
            decision.TargetUnits.Count == 0
            )
        {
            // Pass 처리 (턴 넘김, 대기 연출 등)
            _isExecutingEnemyTurn = false;
            CPrint.Log("턴 종료");
            stateManager?.TurnOver();
            //return;
            yield break;
        }

        if(_entityAnimation == null || _entity.GetAnimator() == null)
        {
            _isExecutingEnemyTurn = false;
            CPrint.Warn("몬스터의 애니메이터가 비어있다");
            stateManager?.TurnOver();
            yield break;
        }

        _entityAnimation.InputAnimationData(_entity.GetAnimator(), decision.SelectedSkill);

        _isExecutingEnemyTurn = false;
        // Play -> 광역 여부 어떻게 되는지 잘 모르겠습니다.
        if (decision.SelectedSkill.AOE)
        {
            _seletedSkill.InputSelectedSkill(_entity, decision.SelectedSkill, _entityAnimation, decision.TargetUnits[0]);
        }

        else
        {
            _seletedSkill.InputSelectedSkill(_entity, decision.SelectedSkill, _entityAnimation, decision.TargetUnits[0]);
        }

        // 대기한번 걸고 (0.5초)
        //yield return new WaitForSeconds(1f);
        //_isExecutingEnemyTurn = false;
        CPrint.Log("턴 종료");
        //stateManager?.TurnOver();

        /*
        //적용은 이렇게 됩니다.
        //선택한 스킬
        CSkillDataSO skill = decision.SelectedSkill;
        // 선택한 타겟
        List<CEntityRuntimeData> targets = decision.TargetUnits;
        */
    }
}
