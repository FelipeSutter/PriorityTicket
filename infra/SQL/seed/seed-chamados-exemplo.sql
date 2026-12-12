-- =====================================================================
-- PriorityTicket - Carga de dados de exemplo (usuários, chamados, comentários e logs)
--
-- Pré-requisito: create-tables-priority-ticket.sql já executado no banco.
-- Execute conectado ao banco "priority_ticket":
--   psql -U postgres -d priority_ticket -f seed/seed-chamados-exemplo.sql
-- Também é executado pela API na inicialização quando Database__SeedOnStartup=true.
--
-- • Idempotente: ids determinísticos; rodar de novo não duplica nada.
-- • Funciona com QUALQUER conjunto de variáveis ativas: as notas de cada chamado
--   são aplicadas às variáveis ordenadas por peso (maior primeiro). Variáveis além
--   da 4ª recebem nota 3. O score é sempre Σ(nota × peso atual).
-- • Aborta se a soma dos pesos das variáveis ativas passar de 1.00.
-- • Cobre todos os status (0..6) e todos os níveis (-1..3), chamados com e sem
--   analista, abertos por usuários, analistas e admin, e casos de fronteira
--   (score exatamente 2.00, 3.50 e 4.50 com os pesos 0.35/0.30/0.20/0.15).
-- • Chamados "Pendente priorização" (status 0) são priorizados automaticamente
--   pela API quando ela iniciar (reenfileiramento na inicialização).
-- • Histórico (tb_logs.user_id = quem fez a mudança): abertura e priorização automática
--   ficam sem usuário (sistema); Em progresso/Resolvido/Fechado/Cancelado ficam com o
--   analista responsável; Repriorizado, com o analista ou, sem analista, com a admin
--   Patrícia. Chamados de exemplo já existentes têm esse histórico preenchido (backfill).
--
-- Senha dos usuários de exemplo: Teste@123, exceto a administradora Patrícia (senha definida pelo autor,
-- fora do repositório) e as duas contas de demonstração, usuario.teste e analista.teste (Demo@2026).
-- =====================================================================

SET client_encoding = 'UTF8';
SET search_path TO priority_ticket;

-- ---------------------------------------------------------------------
-- 1. Usuários de exemplo
-- ---------------------------------------------------------------------
INSERT INTO priority_ticket.tb_user (name, email, password_hash, role, created_at)
SELECT u.name, u.email,
       CASE WHEN u.email = 'patricia.gomes@priorityticket.com'
            THEN 'kglzJknJBCQelWyzh9LlPJw1b+7/azj27mug8EdgKG+O4uEf6/yFVO4k1XErhMBd'  -- administradora: senha própria
            ELSE 'UFRTZWVkVXN1YXJpb3MhIXJw0vEAOS/ARoQ907qQZKBvTYUdcqQhiN6HVE3KR5fs' END,
       u.role,
       NOW() - (u.days_ago || ' days')::interval
FROM (VALUES
    ('Patrícia Gomes',    'patricia.gomes@priorityticket.com',    2, 90),
    ('Bruno Lima',        'bruno.lima@priorityticket.com',        1, 80),
    ('Eduarda Pires',     'eduarda.pires@priorityticket.com',     1, 78),
    ('Rafael Costa',      'rafael.costa@priorityticket.com',      1, 75),
    ('Juliana Martins',   'juliana.martins@priorityticket.com',   1, 70),
    ('Carla Mendes',      'carla.mendes@priorityticket.com',      0, 65),
    ('Diego Ferreira',    'diego.ferreira@priorityticket.com',    0, 64),
    ('Fernanda Rocha',    'fernanda.rocha@priorityticket.com',    0, 62),
    ('Gustavo Alves',     'gustavo.alves@priorityticket.com',     0, 60),
    ('Helena Duarte',     'helena.duarte@priorityticket.com',     0, 58),
    ('Igor Nascimento',   'igor.nascimento@priorityticket.com',   0, 55),
    ('Larissa Teixeira',  'larissa.teixeira@priorityticket.com',  0, 52),
    ('Marcos Vieira',     'marcos.vieira@priorityticket.com',     0, 50)
) AS u(name, email, role, days_ago)
ON CONFLICT (email) DO NOTHING;

-- Bancos já populados com a senha antiga da administradora recebem a senha nova (só se ainda for a antiga).
UPDATE priority_ticket.tb_user
SET password_hash = 'kglzJknJBCQelWyzh9LlPJw1b+7/azj27mug8EdgKG+O4uEf6/yFVO4k1XErhMBd', updated_at = NOW()
WHERE email = 'patricia.gomes@priorityticket.com'
  AND password_hash = 'UFRTZWVkVXN1YXJpb3MhIXJw0vEAOS/ARoQ907qQZKBvTYUdcqQhiN6HVE3KR5fs';

-- Contas de demonstração citadas na monografia (Seção de disponibilização do sistema).
-- Sem administrador. Senha das duas: Demo@2026 (hash PBKDF2-SHA256 no mesmo formato do PasswordService).
INSERT INTO priority_ticket.tb_user (name, email, password_hash, role, created_at)
SELECT u.name, u.email, 'XO1LG4zkN2Vwc7FoTd39i9gHWpWggnpOsJaBdVfOAYyL3opzXiYFoO02BzNpoNxx', u.role, NOW()
FROM (VALUES
    ('Usuário de Teste',  'usuario.teste@priorityticket.com',  0),
    ('Analista de Teste', 'analista.teste@priorityticket.com', 1)
) AS u(name, email, role)
ON CONFLICT (email) DO NOTHING;

-- ---------------------------------------------------------------------
-- 2. Chamados
--    values: notas na ordem das variáveis por peso (Impacto, Urgência, Criticidade, Solução alternativa
--    com os pesos do TCC). assignee = analista responsável (NULL = ninguém assumiu).
--    created_h / updated_h: horas atrás.
-- ---------------------------------------------------------------------
BEGIN;

CREATE TEMP TABLE seed_ticket (
    code       TEXT PRIMARY KEY,
    name       TEXT,
    description TEXT,
    creator    TEXT,
    assignee   TEXT,
    status     INT,
    vals       INT[],
    created_h  INT,
    updated_h  INT
) ON COMMIT DROP;

INSERT INTO seed_ticket VALUES
-- Crítica
('T01', 'Servidor de produção fora do ar', 'O servidor principal de aplicação parou de responder por volta das 14h. Todos os setores estão sem acesso ao sistema.', 'carla.mendes', 'bruno.lima', 2, '{5,5,5,5}', 26, 2),
('T02', 'Sistema de pagamentos indisponível', 'A plataforma de pagamentos retorna erro 503 para todos os clientes desde a madrugada.', 'diego.ferreira', 'eduarda.pires', 2, '{5,5,5,4}', 8, 1),
('T03', 'Falha no banco de dados do ERP', 'O ERP exibe "conexão recusada" ao salvar pedidos. Nenhum pedido está sendo registrado.', 'fernanda.rocha', NULL, 1, '{5,5,4,5}', 3, 3),
('T04', 'Suspeita de vazamento de credenciais no e-mail', 'Vários colaboradores receberam alerta de login suspeito em suas contas corporativas.', 'gustavo.alves', 'rafael.costa', 3, '{5,4,5,5}', 240, 200),
('T05', 'Rede do prédio inteiro sem internet', 'Nenhuma estação do prédio B consegue acessar a internet ou a rede interna.', 'helena.duarte', 'juliana.martins', 4, '{5,5,3,5}', 480, 430),
('T06', 'VPN fora do ar para todos os colaboradores remotos', 'A VPN não autentica nenhum usuário remoto desde a atualização do firewall.', 'igor.nascimento', NULL, 6, '{5,4,4,5}', 30, 5),
('T07', 'Erro ao emitir notas fiscais', 'O módulo fiscal retorna erro de certificado ao emitir NF-e. O faturamento está parado.', 'larissa.teixeira', NULL, 0, '{5,5,5,5}', 1, NULL),
('T33', 'Sistema de vendas fora do ar na loja virtual', 'A loja virtual não carrega o carrinho de compras. Chamado aberto em duplicidade com o de pagamentos.', 'larissa.teixeira', 'rafael.costa', 5, '{5,5,5,3}', 9, 7),
('T30', 'Certificado SSL do site expirando hoje', 'O certificado do site institucional expira às 23h e o navegador já exibe alerta aos clientes.', 'juliana.martins', 'bruno.lima', 2, '{4,5,5,5}', 6, 1),
-- Alta
('T08', 'Erro ao gerar relatório mensal de vendas', 'Ao exportar o relatório de vendas em PDF, o sistema retorna erro 500.', 'diego.ferreira', NULL, 1, '{4,4,4,4}', 50, 50),
('T09', 'Lentidão no ERP financeiro', 'As telas de contas a pagar levam mais de um minuto para abrir desde ontem.', 'marcos.vieira', 'bruno.lima', 2, '{5,3,3,5}', 70, 20),
('T10', 'Portal do cliente com erro 403', 'Clientes relatam erro 403 ao acessar o portal externo após o login.', 'carla.mendes', 'eduarda.pires', 6, '{4,3,4,5}', 140, 12),
('T11', 'Integração com a transportadora falhando', 'Os pedidos não estão sendo enviados para a API da transportadora; a fila de envio cresce.', 'fernanda.rocha', 'rafael.costa', 3, '{3,5,5,1}', 300, 270),
('T12', 'Sistema de ponto eletrônico travando', 'O relógio de ponto trava ao registrar a entrada. Chamado aberto em duplicidade.', 'gustavo.alves', 'juliana.martins', 5, '{5,4,3,1}', 200, 190),
('T13', 'Falha no backup noturno', 'O job de backup das 2h terminou com erro nas últimas três noites.', 'bruno.lima', 'eduarda.pires', 4, '{3,4,4,3}', 600, 550),
('T14', 'E-mails externos não estão chegando', 'Mensagens enviadas por clientes e fornecedores não chegam às caixas do comercial.', 'helena.duarte', NULL, 0, '{4,4,4,4}', 0, NULL),
('T31', 'Antivírus desatualizado em várias estações', 'O painel do antivírus mostra 40 estações sem atualização de definições há uma semana.', 'patricia.gomes', NULL, 1, '{4,4,3,3}', 20, 20),
-- Média
('T15', 'Impressora do financeiro não imprime', 'A impressora compartilhada do financeiro fica com os documentos presos na fila.', 'igor.nascimento', NULL, 1, '{3,3,3,3}', 46, 46),
('T16', 'Acesso negado à pasta compartilhada do RH', 'O time de RH perdeu o acesso à pasta \\arquivos\rh após a troca de servidor.', 'larissa.teixeira', 'rafael.costa', 2, '{2,3,3,5}', 30, 6),
('T17', 'Pacote Office pedindo ativação', 'O Office de seis estações do jurídico voltou a pedir ativação da licença.', 'marcos.vieira', 'juliana.martins', 3, '{3,3,1,5}', 160, 120),
('T18', 'Wi-Fi lento na sala de reuniões', 'As videochamadas na sala de reuniões 3 travam por causa do Wi-Fi.', 'carla.mendes', 'bruno.lima', 4, '{3,1,3,5}', 400, 380),
('T19', 'Atualizar versão do navegador', 'Solicitação de atualização do navegador das máquinas do setor de compras.', 'diego.ferreira', 'eduarda.pires', 5, '{2,3,2,1}', 350, 340),
('T20', 'Monitor piscando', 'O monitor da estação 12 pisca a cada poucos minutos.', 'fernanda.rocha', NULL, 6, '{2,2,2,2}', 90, 10),
('T21', 'Erro ao cadastrar fornecedor no ERP', 'O cadastro de fornecedor não aceita CNPJ com zeros à esquerda.', 'gustavo.alves', NULL, 1, '{3,1,3,5}', 26, 26),
('T32', 'Painel de indicadores de BI sem atualizar', 'O painel de BI da diretoria está com dados de três dias atrás.', 'patricia.gomes', NULL, 0, '{3,3,3,3}', 0, NULL),
-- Baixa
('T22', 'Solicitação de mouse novo', 'O mouse da estação 7 está com o clique falhando.', 'helena.duarte', NULL, 1, '{1,1,1,1}', 72, 72),
('T23', 'Reset de senha do domínio', 'Esqueci a senha do domínio e não consigo acessar a estação.', 'igor.nascimento', 'rafael.costa', 3, '{2,1,1,1}', 220, 218),
('T24', 'Instalar leitor de PDF', 'Preciso de um leitor de PDF para assinar documentos digitalmente.', 'larissa.teixeira', 'juliana.martins', 2, '{1,3,1,1}', 40, 18),
('T25', 'Trocar papel de parede padrão', 'Gostaria de trocar o papel de parede padrão da estação.', 'marcos.vieira', 'bruno.lima', 5, '{1,1,1,1}', 500, 495),
('T26', 'Configurar assinatura de e-mail', 'Solicitação para configurar a assinatura padrão no Outlook.', 'carla.mendes', 'eduarda.pires', 4, '{2,1,3,1}', 700, 690),
('T27', 'Teclado com tecla falhando', 'A tecla "Enter" do teclado da recepção falha às vezes.', 'diego.ferreira', NULL, 6, '{1,1,5,1}', 120, 15),
('T28', 'Acesso ao CRM para novo colaborador', 'Novo colaborador do comercial precisa de acesso ao CRM com perfil vendedor.', 'fernanda.rocha', NULL, 0, '{2,2,2,1}', 0, NULL),
('T29', 'Ramal telefônico sem linha', 'O ramal 2045 está sem linha desde a mudança de mesa.', 'gustavo.alves', 'rafael.costa', 2, '{2,2,2,1}', 54, 30);

-- Comentários: autor precisa ser o criador do chamado ou analista/admin
CREATE TEMP TABLE seed_comment (code TEXT, author TEXT, content TEXT, after_h INT) ON COMMIT DROP;
INSERT INTO seed_comment VALUES
('T01', 'bruno.lima',      'Time de infraestrutura já está investigando. Identificamos pico de CPU no host.', 1),
('T01', 'carla.mendes',    'Obrigada! Algum prazo para voltar? O comercial está parado.', 2),
('T01', 'bruno.lima',      'Reiniciamos o serviço de aplicação e estamos acompanhando os recursos.', 10),
('T02', 'eduarda.pires',   'O gateway de pagamentos confirmou instabilidade do lado deles. Acompanhando.', 2),
('T03', 'fernanda.rocha',  'O erro acontece em todas as filiais.', 1),
('T04', 'rafael.costa',    'Senhas redefinidas e MFA obrigatório ativado para as contas afetadas.', 30),
('T04', 'gustavo.alves',   'Confirmado, consegui acessar com a nova senha.', 36),
('T05', 'juliana.martins', 'Switch principal substituído. Rede normalizada.', 40),
('T06', 'patricia.gomes',  'Repriorizado após a atualização dos pesos das variáveis.', 20),
('T08', 'diego.ferreira',  'O erro ocorre apenas no mês de outubro.', 3),
('T09', 'bruno.lima',      'Índice do banco recriado; acompanhando o tempo de resposta.', 40),
('T10', 'eduarda.pires',   'Regra de firewall corrigida, aguardando validação do cliente.', 100),
('T11', 'rafael.costa',    'Token da API da transportadora estava expirado. Renovado.', 25),
('T12', 'juliana.martins', 'Cancelado: duplicado do chamado do mesmo relógio de ponto.', 8),
('T13', 'eduarda.pires',   'Espaço em disco do servidor de backup ampliado. Job concluído com sucesso.', 45),
('T16', 'rafael.costa',    'Permissões do grupo RH sendo reaplicadas no novo servidor.', 20),
('T17', 'marcos.vieira',   'Aconteceu de novo hoje cedo.', 10),
('T17', 'juliana.martins', 'Licenças reativadas pelo portal da Microsoft.', 30),
('T18', 'bruno.lima',      'Access point trocado de canal; teste realizado na reunião das 10h.', 15),
('T19', 'eduarda.pires',   'Cancelado: a atualização automática já resolveu.', 5),
('T22', 'helena.duarte',   'Pode ser qualquer modelo com fio.', 1),
('T23', 'rafael.costa',    'Senha temporária enviada ao gestor.', 1),
('T24', 'juliana.martins', 'Instalação agendada para o fim do dia.', 15),
('T26', 'eduarda.pires',   'Assinatura configurada conforme o manual da marca.', 8),
('T29', 'rafael.costa',    'Técnico da telefonia agendado para amanhã.', 20),
('T30', 'bruno.lima',      'Renovação solicitada à certificadora; aguardando validação do domínio.', 2);

-- ---------------------------------------------------------------------
-- 3. Gera chamados, variáveis, logs e comentários
-- ---------------------------------------------------------------------
DO $$
DECLARE
    v_weight_sum  NUMERIC;
    v_var_count   INT;
    t             RECORD;
    v_ticket_id   UUID;
    v_creator_id  UUID;
    v_assignee_id UUID;
    v_creator_role INT;
    v_assignee_role INT;
    v_score       NUMERIC;
    v_level       INT;
    v_created     TIMESTAMP;
    v_updated     TIMESTAMP;
    v_path        INT[];
    v_step        INT;
    v_steps       INT;
    v_log_start   TIMESTAMP;
    v_log_end     TIMESTAMP;
    v_inserted    INT := 0;
    v_admin_id    UUID;
    v_backfilled  INT := 0;
BEGIN
    SELECT COALESCE(SUM(weight), 0), COUNT(*) INTO v_weight_sum, v_var_count
    FROM priority_ticket.tb_variables WHERE deleted_at IS NULL;

    IF v_var_count = 0 THEN
        RAISE EXCEPTION 'Nenhuma variável ativa. Execute o create-tables-priority-ticket.sql ou cadastre variáveis antes da carga.';
    END IF;
    SELECT id INTO v_admin_id FROM priority_ticket.tb_user WHERE email = 'patricia.gomes@priorityticket.com';

    IF v_weight_sum > 1 THEN
        RAISE EXCEPTION 'A soma dos pesos das variáveis ativas (%) ultrapassa 1.00. Ajuste os pesos antes da carga.', v_weight_sum;
    END IF;

    FOR t IN SELECT * FROM seed_ticket ORDER BY code LOOP
        v_ticket_id := md5('priorityticket-seed-ticket-' || t.code)::uuid;

        IF EXISTS (SELECT 1 FROM priority_ticket.tb_ticket WHERE id = v_ticket_id) THEN
            CONTINUE;
        END IF;

        SELECT id, role INTO v_creator_id, v_creator_role
        FROM priority_ticket.tb_user WHERE email = t.creator || '@priorityticket.com';
        IF v_creator_id IS NULL THEN
            RAISE EXCEPTION 'Usuário criador % não encontrado.', t.creator;
        END IF;

        v_assignee_id := NULL;
        IF t.assignee IS NOT NULL THEN
            SELECT id, role INTO v_assignee_id, v_assignee_role
            FROM priority_ticket.tb_user WHERE email = t.assignee || '@priorityticket.com';
            IF v_assignee_id IS NULL OR v_assignee_role NOT IN (1, 2) OR v_assignee_id = v_creator_id THEN
                RAISE EXCEPTION 'Analista responsável inválido no chamado % (precisa ser analista/admin e diferente do criador).', t.code;
            END IF;
        ELSIF t.status IN (2, 3, 4, 5) THEN
            RAISE EXCEPTION 'Chamado % com status % precisa de analista responsável.', t.code, t.status;
        END IF;

        v_created := date_trunc('minute', NOW()) - make_interval(hours => t.created_h, mins => 37);
        v_updated := CASE WHEN t.updated_h IS NULL THEN NULL
                          ELSE GREATEST(v_created + interval '5 minutes',
                                        date_trunc('minute', NOW()) - make_interval(hours => t.updated_h, mins => 12)) END;

        -- Score = Σ(nota × peso atual), com as variáveis ordenadas por peso (maior primeiro)
        SELECT ROUND(LEAST(5, GREATEST(0, SUM(COALESCE(t.vals[rn], 3) * weight))), 2) INTO v_score
        FROM (SELECT weight, ROW_NUMBER() OVER (ORDER BY weight DESC, name) AS rn
              FROM priority_ticket.tb_variables WHERE deleted_at IS NULL) v;

        IF t.status = 0 THEN
            v_level := -1;          -- Pendente priorização: ainda não priorizado
        ELSE
            v_level := CASE WHEN v_score >= 4.5 THEN 3 WHEN v_score >= 3.5 THEN 2 WHEN v_score >= 2 THEN 1 ELSE 0 END;
        END IF;

        INSERT INTO priority_ticket.tb_ticket
            (id, user_id, name, description, status, priority_level, priority_score, created_at, updated_at, user_updated_id)
        VALUES
            (v_ticket_id, v_creator_id, t.name, t.description, t.status, v_level,
             CASE WHEN t.status = 0 THEN 0 ELSE v_score END, v_created, v_updated, v_assignee_id);

        INSERT INTO priority_ticket.tb_ticket_variables (ticket_id, variable_id, value, weight_applied, created_at)
        SELECT v_ticket_id, v.id, COALESCE(t.vals[v.rn], 3), v.weight, v_created
        FROM (SELECT id, weight, ROW_NUMBER() OVER (ORDER BY weight DESC, name) AS rn
              FROM priority_ticket.tb_variables WHERE deleted_at IS NULL) v;

        -- Histórico de status coerente com o status final
        v_path := CASE t.status
            WHEN 0 THEN ARRAY[0]
            WHEN 1 THEN ARRAY[0, 1]
            WHEN 2 THEN ARRAY[0, 1, 2]
            WHEN 3 THEN ARRAY[0, 1, 2, 3]
            WHEN 4 THEN ARRAY[0, 1, 2, 3, 4]
            WHEN 5 THEN ARRAY[0, 1, 5]
            WHEN 6 THEN ARRAY[0, 1, 6]
        END;
        v_steps := array_length(v_path, 1);

        FOR v_step IN 1..v_steps LOOP
            IF v_step = 1 THEN
                v_log_start := v_created;
            ELSIF v_step = 2 THEN
                v_log_start := v_created + interval '1 minute';   -- priorização assíncrona
            ELSE
                v_log_start := v_created + interval '1 minute'
                    + ((COALESCE(v_updated, v_created) - v_created - interval '1 minute') * (v_step - 2) / (v_steps - 2));
            END IF;

            IF v_step < v_steps THEN
                v_log_end := CASE WHEN v_step = 1 THEN v_created + interval '1 minute'
                                  ELSE v_created + interval '1 minute'
                                       + ((COALESCE(v_updated, v_created) - v_created - interval '1 minute') * (v_step - 1) / (v_steps - 2)) END;
            ELSE
                v_log_end := NULL;
            END IF;

            -- Passos 1 e 2 (abertura e priorização automática) são do sistema: user_id NULL
            INSERT INTO priority_ticket.tb_logs (ticket_id, status_id, user_id, created_at, ended_at)
            VALUES (v_ticket_id, v_path[v_step],
                    CASE WHEN v_step <= 2 THEN NULL
                         WHEN v_path[v_step] = 6 THEN COALESCE(v_assignee_id, v_admin_id)
                         ELSE v_assignee_id END,
                    v_log_start, v_log_end);
        END LOOP;

        -- Comentários (validando a regra: criador ou analista/admin)
        INSERT INTO priority_ticket.tb_comments (user_id, ticket_id, content, created_at, updated_at)
        SELECT u.id, v_ticket_id, c.content, v_created + make_interval(hours => c.after_h),
               v_created + make_interval(hours => c.after_h)
        FROM seed_comment c
        JOIN priority_ticket.tb_user u ON u.email = c.author || '@priorityticket.com'
        WHERE c.code = t.code AND (u.id = v_creator_id OR u.role IN (1, 2));

        v_inserted := v_inserted + 1;
    END LOOP;

    -- Backfill: chamados de exemplo criados antes da coluna tb_logs.user_id
    UPDATE priority_ticket.tb_logs l
    SET user_id = CASE WHEN l.status_id = 6 THEN COALESCE(tk.user_updated_id, v_admin_id)
                       ELSE tk.user_updated_id END
    FROM priority_ticket.tb_ticket tk
    WHERE l.ticket_id = tk.id
      AND l.user_id IS NULL
      AND l.status_id IN (2, 3, 4, 5, 6)
      AND tk.id IN (SELECT md5('priorityticket-seed-ticket-' || code)::uuid FROM seed_ticket);
    GET DIAGNOSTICS v_backfilled = ROW_COUNT;

    RAISE NOTICE 'Carga concluída: % chamado(s) inserido(s), % registro(s) de histórico atualizado(s). Soma dos pesos ativos: %.',
        v_inserted, v_backfilled, v_weight_sum;
END $$;

COMMIT;
