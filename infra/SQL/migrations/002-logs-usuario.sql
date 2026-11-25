-- =====================================================================
-- Migração 002 - histórico de quem mudou o status (tb_logs.user_id)
-- Para bancos criados antes de 25/11/2026. Execute conectado ao banco "priority_ticket".
-- Idempotente. O script create-tables-priority-ticket.sql (executado pela API quando
-- Database__InitializeOnStartup=true) já aplica esta mesma alteração.
--
-- Os registros antigos ficam com user_id NULL. Para os chamados da carga de exemplo,
-- o seed-chamados-exemplo.sql preenche o user_id do histórico.
-- =====================================================================

SET client_encoding = 'UTF8';
SET search_path TO priority_ticket;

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
