-- =====================================================================
-- Migração 001 - ajustes da revisão de 24/11/2026
-- Para bancos criados com a versão ANTERIOR do create-tables-priority-ticket.sql.
-- Execute conectado ao banco "priority_ticket". Idempotente.
--
-- O que faz:
--   1. Exclusão lógica de variáveis (coluna deleted_at + nome único só entre ativas)
--   2. Excluir analista deixa o chamado sem responsável (FK user_updated_id ON DELETE SET NULL)
--   3. Variável deixa de ser apagada em cascata dos chamados (FK variable_id ON DELETE RESTRICT)
--   4. Status deixa de apagar chamados/logs em cascata
--   5. Carga da tabela tb_status (ids 0..6) e do administrador inicial
-- =====================================================================

SET client_encoding = 'UTF8';
SET search_path TO priority_ticket;

-- Remove todas as FKs de uma coluna (os nomes gerados automaticamente podem variar)
CREATE OR REPLACE FUNCTION pg_temp.drop_fks(p_table TEXT, p_column TEXT) RETURNS VOID AS $$
DECLARE r RECORD;
BEGIN
    FOR r IN
        SELECT DISTINCT c.conname
        FROM pg_constraint c
        JOIN pg_attribute a ON a.attrelid = c.conrelid AND a.attnum = ANY (c.conkey)
        WHERE c.contype = 'f'
          AND c.conrelid = ('priority_ticket.' || p_table)::regclass
          AND a.attname = p_column
    LOOP
        EXECUTE format('ALTER TABLE priority_ticket.%I DROP CONSTRAINT %I', p_table, r.conname);
    END LOOP;
END;
$$ LANGUAGE plpgsql;

-- 1. Exclusão lógica de variáveis
ALTER TABLE priority_ticket.tb_variables ADD COLUMN IF NOT EXISTS deleted_at TIMESTAMP;
ALTER TABLE priority_ticket.tb_variables DROP CONSTRAINT IF EXISTS tb_variables_name_key;
CREATE UNIQUE INDEX IF NOT EXISTS ux_tb_variables_name_active
    ON priority_ticket.tb_variables (name)
    WHERE deleted_at IS NULL;

-- 5a. Status (precisa existir antes de recriar as FKs de status).
-- Renomeia temporariamente os nomes existentes para evitar conflito no UNIQUE(name)
-- e garante que os ids 0..6 tenham exatamente os nomes do StatusEnum.
UPDATE priority_ticket.tb_status SET name = name || ' (old ' || id || ')'
WHERE id NOT BETWEEN 0 AND 6 OR name NOT IN
    ('PendingPrioritization', 'Open', 'InProgress', 'Resolved', 'Closed', 'Cancelled', 'Reprioritized');
UPDATE priority_ticket.tb_status SET name = '__tmp_' || id WHERE id BETWEEN 0 AND 6;
INSERT INTO priority_ticket.tb_status (id, name) VALUES
    (0, 'PendingPrioritization'), (1, 'Open'), (2, 'InProgress'), (3, 'Resolved'),
    (4, 'Closed'), (5, 'Cancelled'), (6, 'Reprioritized')
ON CONFLICT (id) DO UPDATE SET name = EXCLUDED.name;

-- 2. Analista responsável: SET NULL
SELECT pg_temp.drop_fks('tb_ticket', 'user_updated_id');
ALTER TABLE priority_ticket.tb_ticket
    ADD CONSTRAINT fk_ticket_user_updated FOREIGN KEY (user_updated_id)
    REFERENCES priority_ticket.tb_user (id) ON DELETE SET NULL;

-- 3. Variável do chamado: RESTRICT
SELECT pg_temp.drop_fks('tb_ticket_variables', 'variable_id');
ALTER TABLE priority_ticket.tb_ticket_variables
    ADD CONSTRAINT fk_ticket_variables_variable FOREIGN KEY (variable_id)
    REFERENCES priority_ticket.tb_variables (id) ON DELETE RESTRICT;

-- 4. Status sem cascata
SELECT pg_temp.drop_fks('tb_ticket', 'status');
ALTER TABLE priority_ticket.tb_ticket
    ADD CONSTRAINT fk_ticket_status FOREIGN KEY (status) REFERENCES priority_ticket.tb_status (id);

SELECT pg_temp.drop_fks('tb_logs', 'status_id');
ALTER TABLE priority_ticket.tb_logs
    ADD CONSTRAINT fk_logs_status FOREIGN KEY (status_id) REFERENCES priority_ticket.tb_status (id);

-- 5b. Administrador inicial (senha: Admin@123 - troque após o primeiro acesso)
INSERT INTO priority_ticket.tb_user (name, email, password_hash, role)
VALUES ('Administrador', 'admin@priorityticket.com',
        'UHJpb3JpdHlUaWNrZXQhIa0bKWefR+EWG+GklADzJF79EfebZ82mVoWFfO+mqbgr', 2)
ON CONFLICT (email) DO NOTHING;
