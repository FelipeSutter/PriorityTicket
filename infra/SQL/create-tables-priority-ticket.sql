     CREATE EXTENSION IF NOT EXISTS "pgcrypto";
     
	-- Tabela de Usuários
     CREATE TABLE IF NOT EXISTS tb_user (
         id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
         name VARCHAR(255) NOT NULL,
         email VARCHAR(255) NOT NULL UNIQUE,
         password_hash VARCHAR(255) NOT NULL,
         role INTEGER NOT NULL,
         created_at TIMESTAMP NOT NULL DEFAULT NOW(),
         updated_at TIMESTAMP
     );

     -- Tabela de Variáveis
     CREATE TABLE IF NOT EXISTS tb_variables (
         id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
         name VARCHAR(255) NOT NULL UNIQUE,
         description TEXT,
         weight DECIMAL(3, 2) NOT NULL,
         created_at TIMESTAMP NOT NULL DEFAULT NOW(),
         updated_at TIMESTAMP
     );
    
     -- Tabela de Status
     CREATE TABLE IF NOT EXISTS tb_status (
         id SERIAL PRIMARY KEY,
         name VARCHAR(255) NOT NULL UNIQUE
     );    

     -- Tabela de Tickets
     CREATE TABLE IF NOT EXISTS tb_ticket (
         id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
         user_id UUID NOT NULL,
         name VARCHAR(255) NOT NULL,
         description TEXT NOT NULL,
         status INTEGER NOT NULL,
         priority_level INTEGER NOT NULL,
         priority_score DECIMAL(3, 2) NOT NULL DEFAULT 0,
         created_at TIMESTAMP NOT NULL DEFAULT NOW(),
         updated_at TIMESTAMP,
         user_updated_id UUID,
         FOREIGN KEY (user_id) REFERENCES priority_ticket.tb_user(id) ON DELETE cascade,
         FOREIGN KEY (user_updated_id) REFERENCES priority_ticket.tb_user(id) ON DELETE cascade,   
         FOREIGN KEY (status) REFERENCES priority_ticket.tb_status(id) ON DELETE cascade,                  
     );
    
     -- Alterando colunas da tb_ticket
     alter table tb_ticket add foreign key (status) REFERENCES priority_ticket.tb_status(id) ON DELETE cascade;
     alter table tb_ticket add column user_updated_id UUID;
     alter table tb_ticket add foreign key (user_updated_id) REFERENCES priority_ticket.tb_user(id) ON DELETE cascade;

    
    
     -- Tabela de Variáveis do Ticket
     CREATE TABLE IF NOT EXISTS tb_ticket_variables (
         id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
         ticket_id UUID NOT NULL,
         variable_id UUID NOT NULL,
         value INTEGER NOT NULL,
         weight_applied DECIMAL(3, 2) NOT NULL,
         created_at TIMESTAMP NOT NULL DEFAULT NOW(),
         FOREIGN KEY (ticket_id) REFERENCES priority_ticket.tb_ticket(id) ON DELETE CASCADE,
         FOREIGN KEY (variable_id) REFERENCES priority_ticket.tb_variables(id) ON DELETE CASCADE
     );

     -- Tabela de Comentários
     CREATE TABLE IF NOT EXISTS tb_comments (
         id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
         user_id UUID NOT NULL,
         ticket_id UUID NOT NULL,
         content TEXT NOT NULL,
         created_at TIMESTAMP NOT NULL DEFAULT NOW(),
         updated_at TIMESTAMP,
         FOREIGN KEY (user_id) REFERENCES tb_user(id) ON DELETE CASCADE,
         FOREIGN KEY (ticket_id) REFERENCES tb_ticket(id) ON DELETE CASCADE
     );
    
     -- Tabela de Logs
     CREATE TABLE IF NOT EXISTS tb_logs (
         id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
         ticket_id UUID NOT NULL,
         status_id INTEGER NOT NULL,
         created_at TIMESTAMP NOT NULL DEFAULT NOW(),
         ended_at TIMESTAMP,
         FOREIGN KEY (ticket_id) REFERENCES priority_ticket.tb_ticket(id) ON DELETE cascade,
         FOREIGN KEY (status_id) REFERENCES priority_ticket.tb_status(id) ON DELETE cascade                 
     );    
