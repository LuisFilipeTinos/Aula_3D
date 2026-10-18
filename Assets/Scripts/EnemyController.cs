using UnityEngine;
using UnityEngine.AI;

// Garante que o inimigo tenha um NavMeshAgent (quem faz ele andar pela NavMesh).
[RequireComponent(typeof(NavMeshAgent))]
public class EnemyController : MonoBehaviour
{
    // ---------- Configuração (Inspector) ----------
    [SerializeField] Transform player;
    [SerializeField] Transform pointA;             // primeiro ponto da patrulha
    [SerializeField] Transform pointB;             // segundo ponto da patrulha

    [SerializeField] float patrolSpeed = 2f;
    [SerializeField] float chaseSpeed = 4.5f;
    [SerializeField] float detectionRange = 10f;   // perto assim: começa a perseguir
    [SerializeField] float loseRange = 14f;        // longe assim: desiste (maior que detectionRange)
    [SerializeField] float attackRange = 1.8f;     // perto assim: ataca
    [SerializeField] float attackCooldown = 1.5f;  // tempo entre um golpe e outro
    [SerializeField] float attackDuration = 0.8f;  // quanto dura a animação do golpe (menor que o cooldown)

    public bool IsDead { get; private set; }

    // ---------- Internos ----------
    NavMeshAgent agent;
    Animator animator;

    State current;          // estado atual
    PatrolState patrol;     // os três estados possíveis
    ChaseState chase;
    AttackState attack;

    AudioSource deathAudio;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();
        deathAudio = GetComponent<AudioSource>();

        // Cria os estados uma vez só e reaproveita
        patrol = new PatrolState(this);
        chase = new ChaseState(this);
        attack = new AttackState(this);
    }

    void Start()
    {
        // Se ninguém arrastou o player no Inspector, procura pela tag
        if (player == null)
            player = GameObject.FindGameObjectWithTag("Player").transform;

        ChangeState(patrol);    // começa patrulhando
    }

    void Update()
    {
        current.Tick();         // a cada frame, o estado atual decide o que fazer
    }

    void ChangeState(State next)
    {
        current = next;
        current.Enter();        // prepara o novo estado (velocidade, animação...)
    }

    float DistanceToPlayer()
    {
        return Vector3.Distance(transform.position, player.position);
    }

    // =====================================================
    //  ESTADOS
    // =====================================================

    // Molde de todo estado: tem que saber "entrar" e "rodar a cada frame"
    abstract class State
    {
        protected EnemyController ai;
        protected State(EnemyController ai) { this.ai = ai; }

        public abstract void Enter();
        public abstract void Tick();
    }

    // ---------- PATRULHA: vai e volta entre A e B ----------
    class PatrolState : State
    {
        Transform target;   // ponto para onde está indo agora

        public PatrolState(EnemyController ai) : base(ai) { }

        public override void Enter()
        {
            ai.animator.SetBool("Chasing", false);
            ai.agent.isStopped = false;
            ai.agent.speed = ai.patrolSpeed;

            if (target == null)
                target = ai.pointA;

            ai.agent.SetDestination(target.position);
        }

        public override void Tick()
        {
            // Viu o player? Persegue.
            if (ai.DistanceToPlayer() <= ai.detectionRange)
            {
                ai.ChangeState(ai.chase);
                return;
            }

            // Chegou no ponto? Troca para o outro.
            // (pathPending = o caminho ainda está sendo calculado; espera terminar)
            if (!ai.agent.pathPending && ai.agent.remainingDistance < 0.5f)
            {
                if (target == ai.pointA)
                    target = ai.pointB;
                else
                    target = ai.pointA;

                ai.agent.SetDestination(target.position);
            }
        }
    }

    // ---------- PERSEGUIÇÃO: corre atrás do player ----------
    class ChaseState : State
    {
        public ChaseState(EnemyController ai) : base(ai) { }

        public override void Enter()
        {
            ai.animator.SetBool("Chasing", true);
            ai.agent.isStopped = false;
            ai.agent.speed = ai.chaseSpeed;
        }

        public override void Tick()
        {
            ai.agent.SetDestination(ai.player.position);   // atualiza o destino todo frame

            float dist = ai.DistanceToPlayer();

            if (dist <= ai.attackRange)
                ai.ChangeState(ai.attack);      // chegou perto: ataca
            else if (dist > ai.loseRange)
                ai.ChangeState(ai.patrol);      // ficou longe demais: desiste
        }
    }

    // ---------- ATAQUE: para, olha pro player e bate de tempos em tempos ----------
    class AttackState : State
    {
        float timer;    // conta o tempo desde o último golpe

        public AttackState(EnemyController ai) : base(ai) { }

        public override void Enter()
        {
            ai.animator.SetBool("Chasing", false);
            ai.animator.SetTrigger("Attack");
            ai.agent.isStopped = true;          // para de andar
            ai.agent.velocity = Vector3.zero;
            timer = ai.attackCooldown;          // já começa pronto: bate logo ao chegar
        }

        public override void Tick()
        {
            timer += Time.deltaTime;

            // Ainda no meio do golpe? Não vira, não persegue: só espera terminar.
            if (timer < ai.attackDuration)
                return;

            // Player se afastou? Volta a perseguir.
            // (margem de 20% pra não ficar trocando de estado sem parar)
            if (ai.DistanceToPlayer() > ai.attackRange * 1.2f)
            {
                ai.ChangeState(ai.chase);
                return;
            }

            // Olha pro player, sem inclinar pra cima/baixo
            Vector3 lookPos = ai.player.position;
            lookPos.y = ai.transform.position.y;
            ai.transform.LookAt(lookPos);

            // Passou o cooldown? Bate e zera o contador.
            if (timer >= ai.attackCooldown)
            {
                ai.animator.ResetTrigger("Attack");
                ai.animator.SetTrigger("Attack");
                timer = 0f;
            }
        }
    }

    // =====================================================
    //  MORTE
    // =====================================================

    [ContextMenu("Testar morte")]   // permite testar clicando com o botão direito no componente
    public void Die()
    {
        if (IsDead)
            return;
        IsDead = true;

        agent.enabled = false;      // para de andar

        foreach (var c in GetComponentsInChildren<Collider>())
            c.enabled = false;      // não bloqueia nem recebe mais golpes

        animator.SetTrigger("Dead");

        deathAudio.Play();

        enabled = false;            // desliga o Update: a IA para
        Destroy(gameObject, 5f);    // some da cena depois de 5 segundos
    }

    // Desenha os alcances na Scene quando o inimigo está selecionado
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}