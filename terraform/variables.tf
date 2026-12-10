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
