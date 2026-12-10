output "database_name" {
  description = "Nome do database PostgreSQL deste serviço."
  value       = google_sql_database.service.name
}

output "db_user" {
  description = "Usuário SQL da aplicação."
  value       = google_sql_user.app.name
}

output "instance_name" {
  description = "Nome da instância Cloud SQL deste serviço."
  value       = google_sql_database_instance.main.name
}

output "connection_name" {
  description = "Connection name do Cloud SQL (project:region:instance)."
  value       = google_sql_database_instance.main.connection_name
}

output "app_config_secret_id" {
  description = "Secret Manager id do JSON de app config."
  value       = google_secret_manager_secret.app_config.secret_id
}

output "upload_subscription_id" {
  description = "Subscription de upload-video-atualizado."
  value       = google_pubsub_subscription.upload_video_atualizado.name
}

output "processamento_subscription_id" {
  description = "Subscription de processamento-video-atualizado."
  value       = google_pubsub_subscription.processamento_video_atualizado.name
}

output "upload_dlq_topic_id" {
  description = "Tópico DLQ da subscription de upload."
  value       = google_pubsub_topic.upload_dlq.name
}

output "processamento_dlq_topic_id" {
  description = "Tópico DLQ da subscription de processamento."
  value       = google_pubsub_topic.processamento_dlq.name
}
