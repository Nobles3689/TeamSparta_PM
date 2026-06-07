using System.Collections;
using System.Collections.Generic;
using OpenAI;
using UnityEngine;
using UnityEngine.Events;

// Portfolio excerpt from Assets/+---Code/I +---Scripts/II +---Player/III +---Squad/SquadController.cs
// Executes LLM-generated commands through queues, UnityEvents, and squad action coroutines.
public class SquadController : MonoBehaviour
{
    public Squad squad;

    public Queue<Command> receivedCommands = new();
    public Queue<Command> reservedCommands = new();

    public UnityEvent onCommandReceived;
    public UnityEvent onCommandReserved;

    private bool isCommandCompleted = true;
    private Coroutine currentCoroutine;

    private void Start()
    {
        onCommandReceived.RemoveAllListeners();
        onCommandReceived.AddListener(ReserveCommand);

        onCommandReserved.RemoveAllListeners();
        onCommandReserved.AddListener(ExecuteCommand);

        squad.leaderUnit.onCommandCompleted.RemoveAllListeners();
        squad.leaderUnit.onCommandCompleted.AddListener(CompletedCommand);

        SquadCommandDispatcherExcerpt.AddSquadController(this);
    }

    private void OnDestroy()
    {
        onCommandReceived.RemoveAllListeners();
        onCommandReserved.RemoveAllListeners();
        squad.leaderUnit.onCommandCompleted.RemoveAllListeners();

        SquadCommandDispatcherExcerpt.RemoveSquadController(this);
    }

    private void ReserveCommand()
    {
        if (receivedCommands.Count <= 0)
        {
            return;
        }

        if (currentCoroutine != null)
        {
            reservedCommands.Clear();
            StopCoroutine(currentCoroutine);
        }

        do
        {
            Command command = receivedCommands.Dequeue();

            if (command.Action == 0)
            {
                reservedCommands.Clear();
                reservedCommands.Enqueue(command);
                break;
            }

            reservedCommands.Enqueue(command);
        }
        while (receivedCommands.Count > 0);

        onCommandReserved.Invoke();
    }

    private void ExecuteCommand()
    {
        currentCoroutine = StartCoroutine(ExecuteCommandCoroutine());
    }

    private IEnumerator ExecuteCommandCoroutine()
    {
        squad.StagingTargetPos = squad.squadTarget.position;

        while (reservedCommands.Count > 0)
        {
            Command command = reservedCommands.Dequeue();

            if (command.Squad != squad.squadNumber && command.Squad != 0)
            {
                continue;
            }

            isCommandCompleted = false;

            switch (command.Action)
            {
                case 0:
                    yield return StartCoroutine(SquadStop());
                    isCommandCompleted = true;
                    break;

                case 1:
                    if (command.Dir == 0)
                    {
                        yield return StartCoroutine(SquadMove(command.Pos));
                    }
                    else
                    {
                        float distance = command.Pos.x == 0.0f ? command.Pos.y : command.Pos.x;
                        yield return StartCoroutine(SquadMove(command.Dir, Mathf.Abs(distance)));
                    }
                    break;

                case 2:
                    yield return StartCoroutine(SquadHold());
                    break;

                case 3:
                    if (command.Dir == 0)
                    {
                        yield return StartCoroutine(SquadAttack(command.Pos));
                    }
                    else
                    {
                        float distance = command.Pos.x == 0.0f ? command.Pos.y : command.Pos.x;
                        yield return StartCoroutine(SquadAttack(command.Dir, Mathf.Abs(distance)));
                    }
                    break;

                case 4:
                    if (squad.leaderUnit.hp.currentHp <= squad.leaderUnit.hp.maxHp / 2)
                    {
                        yield return StartCoroutine(SquadRepair());
                    }
                    else
                    {
                        isCommandCompleted = true;
                    }
                    break;

                case 5:
                    if ((int)command.Pos.x != 0)
                    {
                        yield return StartCoroutine(SquadSupport((int)command.Pos.x));
                    }
                    else
                    {
                        isCommandCompleted = true;
                    }
                    break;

                case 6:
                    yield return StartCoroutine(SquadMove(squad.StagingTargetPos));
                    break;
            }

            while (!isCommandCompleted)
            {
                yield return null;
            }
        }
    }

    private void CompletedCommand()
    {
        isCommandCompleted = true;
    }

    public int GetSquadNumber()
    {
        return squad.squadNumber;
    }

    private Vector3 CalculateTargetPos(Vector3 origin, Vector3 dir)
    {
        Physics.Raycast(origin, dir, out RaycastHit hit, Mathf.Infinity, LayerMask.GetMask("Ground"));

        if (hit.collider == null)
        {
            Vector3 squadTargetPos = squad.squadTarget.position;
            squadTargetPos.y = 0;

            Vector3 diff = origin - squadTargetPos;
            int loopCount = 0;

            do
            {
                loopCount++;
                origin = origin - diff.normalized * diff.magnitude * 0.05f;
                Physics.Raycast(origin, dir, out hit, Mathf.Infinity, LayerMask.GetMask("Ground"));
            }
            while (hit.collider == null && loopCount <= 20);
        }

        return hit.point;
    }

    private IEnumerator SquadStop()
    {
        foreach (Unit unit in squad.units)
        {
            unit.SetUnitStateForCommand(unit.transform, false, false, UnitState.Stopped);
        }

        yield return null;
    }

    private IEnumerator SquadMove(Vector2 pos)
    {
        squad.squadTarget.position = CalculateTargetPos(new Vector3(pos.x, 1000, pos.y), Vector3.down);

        foreach (Unit unit in squad.units)
        {
            unit.SetUnitStateForCommand(squad.squadTarget, false, true, UnitState.Moving);
        }

        yield return null;
    }

    private IEnumerator SquadMove(Vector3 pos)
    {
        squad.squadTarget.position = CalculateTargetPos(new Vector3(pos.x, 1000, pos.z), Vector3.down);

        foreach (Unit unit in squad.units)
        {
            unit.SetUnitStateForCommand(squad.squadTarget, false, true, UnitState.Moving);
        }

        yield return null;
    }

    private IEnumerator SquadMove(int dir, float distance)
    {
        Vector3 moveDir = dir switch
        {
            1 => Vector3.forward,
            2 => Vector3.right,
            3 => Vector3.back,
            4 => Vector3.left,
            _ => Vector3.zero
        };

        squad.squadTarget.position = CalculateTargetPos(
            squad.squadTarget.position + moveDir * distance,
            Vector3.down
        );

        foreach (Unit unit in squad.units)
        {
            unit.SetUnitStateForCommand(squad.squadTarget, false, true, UnitState.Moving);
        }

        yield return null;
    }

    private IEnumerator SquadHold()
    {
        foreach (Unit unit in squad.units)
        {
            unit.SetUnitStateForCommand(unit.transform, true, false, UnitState.Holding);
        }

        yield return null;
    }

    private IEnumerator SquadAttack(Vector2 pos)
    {
        squad.squadTarget.position = CalculateTargetPos(new Vector3(pos.x, 1000, pos.y), Vector3.down);

        foreach (Unit unit in squad.units)
        {
            unit.SetUnitStateForCommand(squad.squadTarget, true, true, UnitState.Moving);
        }

        yield return null;
    }

    private IEnumerator SquadAttack(int dir, float distance)
    {
        Vector3 moveDir = dir switch
        {
            1 => Vector3.forward,
            2 => Vector3.right,
            3 => Vector3.back,
            4 => Vector3.left,
            _ => Vector3.zero
        };

        squad.squadTarget.position = CalculateTargetPos(
            squad.squadTarget.position + moveDir * distance,
            Vector3.down
        );

        foreach (Unit unit in squad.units)
        {
            unit.SetUnitStateForCommand(squad.squadTarget, true, true, UnitState.Moving);
        }

        yield return null;
    }

    private IEnumerator SquadRepair()
    {
        Vector3 pos = GameManager.Instance.mainBase.transform.position;
        squad.squadTarget.position = CalculateTargetPos(new Vector3(pos.x, 1000, pos.z), Vector3.down);

        foreach (Unit unit in squad.units)
        {
            unit.SetUnitStateForCommand(squad.squadTarget, false, true, UnitState.Repair);
        }

        yield return null;
    }

    private IEnumerator SquadSupport(int squadNumber)
    {
        Vector3 pos = UnitManager.Instance.squads[squadNumber].squadTarget.position;
        squad.squadTarget.position = pos;

        foreach (Unit unit in squad.units)
        {
            unit.SetUnitStateForCommand(squad.squadTarget, false, true, UnitState.Support);
        }

        yield return null;
    }
}
