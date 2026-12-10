variable "project_id" {
  type        = string
  description = "GCP project ID da demo."
  default     = "fiap-x-vcosta"
}

variable "region" {
  type        = string
  description = "Região primária."
  default     = "us-central1"
}

variable "db_instance_name" {
  type        = string
  description = "Nome da instância Cloud SQL deste serviço."
  default     = "notificacao-service-pg"
}

variable "db_tier" {
  type        = string
  description = "Tier da instância Cloud SQL."
  default     = "db-f1-micro"
}

variable "pubsub_max_delivery_attempts" {
  type        = number
  description = "Tentativas antes da DLQ (mínimo GCP = 5)."
  default     = 5
}

variable "sendgrid_api_key" {
  type        = string
  description = "API key do SendGrid gravada no Secret Manager (vazia no plan/CI; obrigatória no apply real)."
  sensitive   = true
  default     = ""
}

variable "email_from_email" {
  type        = string
  description = "Endereço remetente verificado no SendGrid (vazio no plan/CI; obrigatório no apply real)."
  sensitive   = true
  default     = ""
}

variable "email_from_name" {
  type        = string
  description = "Nome exibido do remetente."
  default     = "FIAP X"
}
