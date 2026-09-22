using UnityEngine;
using UnityEngine.AI;

//Garante que qualquer GameObject com esse script também tenha um NavMeshAgent
//(o componente que faz o pathfinding pela NavMesh).
//Se você tentar adicionar o script sem isso, a Unity adiciona o componente automaticamente.

[RequireComponent(typeof(NavMeshAgent))]
public class EnemyController : MonoBehaviour
{
    // ---------- Configuração (Inspector) ----------
    [SerializeField] Transform player;
    [SerializeField] Transform[] patrolPoints;

    [SerializeField] float patrolSpeed = 2f;
    [SerializeField] float chaseSpeed = 4.5f;
    [SerializeField] float detectionRange = 10f;
    [SerializeField] float loseRange = 14f;        // maior que detectionRange, pra não ficar alternando
    [SerializeField] float attackRange = 1.8f;
    [SerializeField] float attackCooldown = 1.5f;
    [SerializeField] float waitAtPoint = 1f;
    [SerializeField] float attackTimeout = 2f;   // segurança: tempo máximo travado num golpe

    // ---------- Parâmetros do Animator ----------
    static readonly int ChasingParam = Animator.StringToHash("Chasing");
    static readonly int AttackParam = Animator.StringToHash("Attack");
    static readonly int DeadParam = Animator.StringToHash("Dead");

    public bool IsDead { get; private set; }


    // ---------- Internos ----------
    NavMeshAgent agent;
    Animator animator;

    State current;
    PatrolState patrol;
    ChaseState chase;
    AttackState attack;

    float GetDistanceToPlayer()
    {
        return Vector3.Distance(transform.position, player.position);
    }

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();

        patrol = new PatrolState(this);
        chase = new ChaseState(this);
        attack = new AttackState(this);
    }

    void Start()
    {
        if (player == null)
            player = GameObject.FindGameObjectWithTag("Player").transform;

        ChangeState(patrol);
    }

    void Update()
    {
        current.Tick();
    }

    void ChangeState(State next)
    {
        current?.Exit();
        current = next;
        current.Enter();
    }

    bool IsAttackPlaying()
    {
        var cur = animator.GetCurrentAnimatorStateInfo(0);
        var nxt = animator.GetNextAnimatorStateInfo(0);

        if (cur.IsTag("Attack") || (animator.IsInTransition(0) && nxt.IsTag("Attack")))
            return true;
        else
            return false;
    }

    // =====================================================
    //  ESTADOS
    // =====================================================

    abstract class State
    {
        protected EnemyController ai;
        protected State(EnemyController ai) 
        { 
            this.ai = ai; 
        }

        public virtual void Enter() { } //Opcional sobrescrever
        public abstract void Tick(); //Obrigatório sobrescrever
        public virtual void Exit() { } //Opcional sobrescrever
    }

    class PatrolState : State
    {
        int index;
        float waitTimer;

        public PatrolState(EnemyController ai) : base(ai) { }

        public override void Enter()
        {
            ai.animator.SetBool(ChasingParam, false);
            ai.agent.isStopped = false;
            ai.agent.speed = ai.patrolSpeed;
            ai.agent.stoppingDistance = 0.3f;
            waitTimer = 0f;
            GoToCurrentPoint();
        }

        public override void Tick()
        {
            if (ai.GetDistanceToPlayer() <= ai.detectionRange)
            {
                ai.ChangeState(ai.chase);
                return;
            }

            if (ai.patrolPoints.Length == 0) return;

            if (!ai.agent.pathPending && ai.agent.remainingDistance <= ai.agent.stoppingDistance + 0.1f)
            {
                waitTimer += Time.deltaTime;
                if (waitTimer >= ai.waitAtPoint)
                {
                    waitTimer = 0f;
                    index = (index + 1) % ai.patrolPoints.Length;
                    GoToCurrentPoint();
                }
            }
        }

        void GoToCurrentPoint()
        {
            if (ai.patrolPoints.Length > 0)
                ai.agent.SetDestination(ai.patrolPoints[index].position);
        }
    }

    class ChaseState : State
    {
        public ChaseState(EnemyController ai) : base(ai) { }

        public override void Enter()
        {
            ai.animator.SetBool(ChasingParam, true);
            ai.agent.isStopped = false;
            ai.agent.speed = ai.chaseSpeed;
            ai.agent.stoppingDistance = ai.attackRange * 0.8f;
        }

        public override void Tick()
        {
            ai.agent.SetDestination(ai.player.position);

            float dist = ai.GetDistanceToPlayer();

            if (dist <= ai.attackRange) 
                ai.ChangeState(ai.attack);
            else if (dist > ai.loseRange) 
                ai.ChangeState(ai.patrol);
        }
    }

    class AttackState : State
    {
        float lastAttackTime;
        float attackStartTime;
        bool attacking;     // um golpe foi disparado
        bool attackSeen;    // o Animator já entrou no estado de ataque

        public AttackState(EnemyController ai) : base(ai) { }

        public override void Enter()
        {
            ai.animator.SetBool(ChasingParam, false);
            ai.agent.isStopped = true;
            ai.agent.velocity = Vector3.zero;
            attacking = false;
            lastAttackTime = Time.time - ai.attackCooldown; // ataca logo ao chegar
        }

        public override void Tick()
        {
            // Durante o golpe: não vira e não persegue
            if (attacking)
            {
                bool playing = ai.IsAttackPlaying();
                if (playing) 
                    attackSeen = true;

                bool finished = attackSeen && !playing;
                bool timedOut = Time.time - attackStartTime > ai.attackTimeout;

                if (finished || timedOut) 
                    attacking = false;
                else 
                    return;
            }

            // Golpe terminou (ou ainda não começou): decide o que fazer
            if (ai.GetDistanceToPlayer() > ai.attackRange * 1.2f)
            {
                ai.ChangeState(ai.chase);   // saiu do alcance: volta a perseguir
                return;
            }

            FacePlayer();

            if (Time.time >= lastAttackTime + ai.attackCooldown)
                StartAttack();              // ainda no alcance: bate de novo
        }

        public override void Exit()
        {
            attacking = false;
            ai.animator.ResetTrigger(AttackParam);
            ai.agent.isStopped = false;
        }

        void StartAttack()
        {
            attacking = true;
            attackSeen = false;
            attackStartTime = Time.time;
            lastAttackTime = Time.time;
            ai.animator.ResetTrigger(AttackParam);
            ai.animator.SetTrigger(AttackParam);
        }

        void FacePlayer()
        {
            Vector3 dir = ai.player.position - ai.transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.01f)
            {
                Quaternion target = Quaternion.LookRotation(dir);
                ai.transform.rotation = Quaternion.Slerp(ai.transform.rotation, target, 10f * Time.deltaTime);
            }
        }
    }

    [ContextMenu("Testar morte")]
    public void Die()
    {
        if (IsDead) 
            return;
        IsDead = true;

        agent.isStopped = true;
        agent.velocity = Vector3.zero;
        agent.enabled = false;

        foreach (var c in GetComponentsInChildren<Collider>())
            c.enabled = false;

        animator.ResetTrigger(AttackParam);
        animator.SetTrigger(DeadParam);

        enabled = false;               // para o Update: a IA não roda mais
        Destroy(gameObject, 5f);       // some da cena 5 segundos depois
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow; Gizmos.DrawWireSphere(transform.position, detectionRange);
        Gizmos.color = Color.red; Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}