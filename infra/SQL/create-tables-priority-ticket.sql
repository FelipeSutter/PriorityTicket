-- =====================================================================
-- PriorityTicket - Script de criação do banco (PostgreSQL 13+)
-- Execute conectado ao banco "priority_ticket":
--   CREATE DATABASE priority_ticket;   (uma única vez, fora deste script)
--   psql -U postgres -d priority_ticket -f create-tables-priority-ticket.sql
-- Também é executado pela API na inicialização quando Database__InitializeOnStartup=true.
-- O script é idempotente (pode ser executado mais de uma vez).
-- Para bancos criados com a versão anterior do script, use
-- migrations/001-ajustes-revisao.sql (a coluna tb_logs.user_id, da migração 002,
-- também é acrescentada por este script).
-- =====================================================================

-- gen_random_uuid() é nativo a partir do PostgreSQL 13. A extensão pgcrypto só é
-- necessária em versões antigas; em bancos gerenciados sem permissão, segue sem ela.
DO $$
BEGIN
    CREATE EXTENSION IF NOT EXISTS "pgcrypto";
EXCEPTION WHEN insufficient_privilege THEN
    RAISE NOTICE 'Sem permissão para criar a extensão pgcrypto; usando gen_random_uuid() nativo.';
END $$;

CREATE SCHEMA IF NOT EXISTS priority_ticket;
SET client_encoding = 'UTF8';
SET search_path TO priority_ticket;

-- ---------------------------------------------------------------------
-- Usuários
-- role: 0 = User, 1 = Analyst, 2 = Admin
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS priority_ticket.tb_user (
    id            UUID         PRIMARY KEY DEFAULT gen_random_uuid(),
    name          VARCHAR(255) NOT NULL,
    email         VARCHAR(255) NOT NULL UNIQUE,
    password_hash VARCHAR(255) NOT NULL,
    role          INTEGER      NOT NULL CHECK (role IN (0, 1, 2)),
    created_at    TIMESTAMP    NOT NULL DEFAULT NOW(),
    updated_at    TIMESTAMP
);

-- ---------------------------------------------------------------------
-- Variáveis de priorização
-- Exclusão lógica (deleted_at): variáveis excluídas continuam vinculadas
-- aos chamados antigos, mas não aparecem mais para novos chamados.
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS priority_ticket.tb_variables (
    id          UUID         PRIMARY KEY DEFAULT gen_random_uuid(),
    name        VARCHAR(255) NOT NULL,
    description TEXT,
    weight      DECIMAL(3, 2) NOT NULL CHECK (weight > 0 AND weight < 1),
    created_at  TIMESTAMP    NOT NULL DEFAULT NOW(),
    updated_at  TIMESTAMP,
    deleted_at  TIMESTAMP
);

-- Nome único somente entre variáveis ativas
CREATE UNIQUE INDEX IF NOT EXISTS ux_tb_variables_name_active
    ON priority_ticket.tb_variables (name)
    WHERE deleted_at IS NULL;

-- ---------------------------------------------------------------------
-- Status (domínio do StatusEnum)
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS priority_ticket.tb_status (
    id   INTEGER      PRIMARY KEY,
    name VARCHAR(255) NOT NULL UNIQUE
);

-- ---------------------------------------------------------------------
-- Chamados
-- priority_level: -1 NotPrioritized, 0 Low, 1 Medium, 2 High, 3 Critical
-- user_updated_id: analista responsável. Se o analista for excluído,
-- o chamado permanece, sem analista responsável (SET NULL).
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS priority_ticket.tb_ticket (
    id              UUID          PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id         UUID          NOT NULL,
    name            VARCHAR(255)  NOT NULL,
    description     TEXT          NOT NULL,
    status          INTEGER       NOT NULL,
    priority_level  INTEGER       NOT NULL,
    priority_score  DECIMAL(3, 2) NOT NULL DEFAULT 0,
    created_at      TIMESTAMP     NOT NULL DEFAULT NOW(),
    updated_at      TIMESTAMP,
    user_updated_id UUID,
    CONSTRAINT fk_ticket_user         FOREIGN KEY (user_id)         REFERENCES priority_ticket.tb_user (id)   ON DELETE CASCADE,
    CONSTRAINT fk_ticket_user_updated FOREIGN KEY (user_updated_id) REFERENCES priority_ticket.tb_user (id)   ON DELETE SET NULL,
    CONSTRAINT fk_ticket_status       FOREIGN KEY (status)          REFERENCES priority_ticket.tb_status (id)
);

CREATE INDEX IF NOT EXISTS ix_tb_ticket_ranking
    ON priority_ticket.tb_ticket (priority_level DESC, priority_score DESC, created_at);
CREATE INDEX IF NOT EXISTS ix_tb_ticket_user ON priority_ticket.tb_ticket (user_id);

-- ---------------------------------------------------------------------
-- Variáveis do chamado (nota 1-5 + peso aplicado no momento da criação)
-- variable_id sem cascata: a variável nunca é apagada fisicamente.
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS priority_ticket.tb_ticket_variables (
    id             UUID          PRIMARY KEY DEFAULT gen_random_uuid(),
    ticket_id      UUID          NOT NULL,
    variable_id    UUID          NOT NULL,
    value          INTEGER       NOT NULL CHECK (value BETWEEN 1 AND 5),
    weight_applied DECIMAL(3, 2) NOT NULL,
    created_at     TIMESTAMP     NOT NULL DEFAULT NOW(),
    CONSTRAINT fk_ticket_variables_ticket   FOREIGN KEY (ticket_id)   REFERENCES priority_ticket.tb_ticket (id)    ON DELETE CASCADE,
    CONSTRAINT fk_ticket_variables_variable FOREIGN KEY (variable_id) REFERENCES priority_ticket.tb_variables (id) ON DELETE RESTRICT
);

CREATE INDEX IF NOT EXISTS ix_tb_ticket_variables_ticket ON priority_ticket.tb_ticket_variables (ticket_id);

-- ---------------------------------------------------------------------
-- Comentários
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS priority_ticket.tb_comments (
    id         UUID      PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id    UUID      NOT NULL,
    ticket_id  UUID      NOT NULL,
    content    TEXT      NOT NULL,
    created_at TIMESTAMP NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMP,
    CONSTRAINT fk_comments_user   FOREIGN KEY (user_id)   REFERENCES priority_ticket.tb_user (id)   ON DELETE CASCADE,
    CONSTRAINT fk_comments_ticket FOREIGN KEY (ticket_id) REFERENCES priority_ticket.tb_ticket (id) ON DELETE CASCADE
);

CREATE INDEX IF NOT EXISTS ix_tb_comments_ticket ON priority_ticket.tb_comments (ticket_id);

-- ---------------------------------------------------------------------
-- Logs de status: histórico do chamado (relação ternária chamado × status × usuário).
-- ended_at é preenchido quando o chamado muda de status; user_id = quem fez a mudança.
-- Se o usuário for excluído, o histórico é preservado (SET NULL).
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS priority_ticket.tb_logs (
    id         UUID      PRIMARY KEY DEFAULT gen_random_uuid(),
    ticket_id  UUID      NOT NULL,
    status_id  INTEGER   NOT NULL,
    user_id    UUID,
    created_at TIMESTAMP NOT NULL DEFAULT NOW(),
    ended_at   TIMESTAMP,
    CONSTRAINT fk_logs_ticket FOREIGN KEY (ticket_id) REFERENCES priority_ticket.tb_ticket (id) ON DELETE CASCADE,
    CONSTRAINT fk_logs_status FOREIGN KEY (status_id) REFERENCES priority_ticket.tb_status (id),
    CONSTRAINT fk_logs_user   FOREIGN KEY (user_id)   REFERENCES priority_ticket.tb_user (id)   ON DELETE SET NULL
);

CREATE INDEX IF NOT EXISTS ix_tb_logs_ticket ON priority_ticket.tb_logs (ticket_id);

-- Usuário que fez a mudança de status (NULL = mudança feita pelo sistema:
-- abertura em "Pendente priorização" e "Aberto" pela priorização automática).
-- Bancos criados antes desta coluna recebem-na aqui (idempotente).
ALTER TABLE priority_ticket.tb_logs ADD COLUMN IF NOT EXISTS user_id UUID;

DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint
        WHERE conname = 'fk_logs_user' AND conrelid = 'priority_ticket.tb_logs'::regclass
    ) THEN
        ALTER TABLE priority_ticket.tb_logs
            ADD CONSTRAINT fk_logs_user FOREIGN KEY (user_id)
            REFERENCES priority_ticket.tb_user (id) ON DELETE SET NULL;
    END IF;
END $$;

CREATE INDEX IF NOT EXISTS ix_tb_logs_user ON priority_ticket.tb_logs (user_id);

-- =====================================================================
-- Carga inicial
-- =====================================================================

-- Status (ids iguais ao StatusEnum do back-end)
INSERT INTO priority_ticket.tb_status (id, name) VALUES
    (0, 'PendingPrioritization'),
    (1, 'Open'),
    (2, 'InProgress'),
    (3, 'Resolved'),
    (4, 'Closed'),
    (5, 'Cancelled'),
    (6, 'Reprioritized')
ON CONFLICT (id) DO NOTHING;

-- Variáveis do modelo de priorização do TCC (soma dos pesos = 1.00)
INSERT INTO priority_ticket.tb_variables (name, description, weight)
SELECT v.name, v.description, v.weight
FROM (VALUES
    ('Impacto',             'Alcance do problema: de 1 (apenas um usuário) a 5 (empresa inteira).',              0.35),
    ('Urgência',            'Necessidade de rapidez: de 1 (pode esperar dias) a 5 (resolver imediatamente).',  0.30),
    ('Criticidade',         'Criticidade do serviço: de 1 (sistema secundário) a 5 (financeiro/operacional).', 0.20),
    ('Solução alternativa', 'Existe workaround? 1 = existe solução alternativa, 5 = não existe alternativa.',   0.15)
) AS v(name, description, weight)
WHERE NOT EXISTS (SELECT 1 FROM priority_ticket.tb_variables WHERE deleted_at IS NULL);

-- Administrador inicial (o cadastro público não permite criar Admin)
INSERT INTO priority_ticket.tb_user (name, email, password_hash, role)
VALUES ('Administrador', 'admin@priorityticket.com',
        'iaif30YvE3T4FAwkvBqOgqCu2R04qNbGZBbBGFgbZk3Q4Fgc9pHj8bgH796L7eb0', 2)
ON CONFLICT (email) DO NOTHING;

-- Bancos criados com a senha padrão antiga recebem a senha nova. Só troca se o hash ainda for o antigo,
-- então uma senha alterada depois pela interface é mantida.
UPDATE priority_ticket.tb_user
SET password_hash = 'iaif30YvE3T4FAwkvBqOgqCu2R04qNbGZBbBGFgbZk3Q4Fgc9pHj8bgH796L7eb0', updated_at = NOW()
WHERE email = 'admin@priorityticket.com'
  AND password_hash = 'UHJpb3JpdHlUaWNrZXQhIa0bKWefR+EWG+GklADzJF79EfebZ82mVoWFfO+mqbgr';
