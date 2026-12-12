resource "google_pubsub_topic" "upload_dlq" {
  name    = "notificacao-upload-video-atualizado-dlq"
  project = var.project_id

  message_storage_policy {
    allowed_persistence_regions = [var.region]
  }

  labels = {
    service = "notificacao-service"
    purpose = "dlq"
  }
}

resource "google_pubsub_topic" "processamento_dlq" {
  name    = "notificacao-processamento-video-atualizado-dlq"
  project = var.project_id

  message_storage_policy {
    allowed_persistence_regions = [var.region]
  }

  labels = {
    service = "notificacao-service"
    purpose = "dlq"
  }
}

resource "google_pubsub_subscription" "upload_video_atualizado" {
  name    = "notificacao-upload-video-atualizado"
  project = var.project_id
  topic   = local.topic_upload_video_atualizado
  filter  = "attributes.resultado = \"falha\""

  ack_deadline_seconds = 30

  retry_policy {
    minimum_backoff = "10s"
    maximum_backoff = "600s"
  }

  dead_letter_policy {
    dead_letter_topic     = google_pubsub_topic.upload_dlq.id
    max_delivery_attempts = var.pubsub_max_delivery_attempts
  }

  expiration_policy {
    ttl = ""
  }

  labels = {
    service = "notificacao-service"
  }
}

resource "google_pubsub_subscription" "processamento_video_atualizado" {
  name    = "notificacao-processamento-video-atualizado"
  project = var.project_id
  topic   = local.topic_processamento_video_atualizado
  filter  = "attributes.status = \"sucesso\" OR attributes.status = \"falha\""

  ack_deadline_seconds = 30

  retry_policy {
    minimum_backoff = "10s"
    maximum_backoff = "600s"
  }

  dead_letter_policy {
    dead_letter_topic     = google_pubsub_topic.processamento_dlq.id
    max_delivery_attempts = var.pubsub_max_delivery_attempts
  }

  expiration_policy {
    ttl = ""
  }

  labels = {
    service = "notificacao-service"
  }
}

resource "google_pubsub_subscription_iam_member" "upload_subscriber" {
  subscription = google_pubsub_subscription.upload_video_atualizado.name
  role         = "roles/pubsub.subscriber"
  member       = local.runtime_sa_member
  project      = var.project_id
}

resource "google_pubsub_subscription_iam_member" "processamento_subscriber" {
  subscription = google_pubsub_subscription.processamento_video_atualizado.name
  role         = "roles/pubsub.subscriber"
  member       = local.runtime_sa_member
  project      = var.project_id
}

resource "google_pubsub_topic_iam_member" "upload_dlq_pubsub_publisher" {
  topic   = google_pubsub_topic.upload_dlq.name
  role    = "roles/pubsub.publisher"
  member  = local.pubsub_service_agent
  project = var.project_id
}

resource "google_pubsub_topic_iam_member" "processamento_dlq_pubsub_publisher" {
  topic   = google_pubsub_topic.processamento_dlq.name
  role    = "roles/pubsub.publisher"
  member  = local.pubsub_service_agent
  project = var.project_id
}

resource "google_pubsub_subscription_iam_member" "upload_pubsub_subscriber" {
  subscription = google_pubsub_subscription.upload_video_atualizado.name
  role         = "roles/pubsub.subscriber"
  member       = local.pubsub_service_agent
  project      = var.project_id
}

resource "google_pubsub_subscription_iam_member" "processamento_pubsub_subscriber" {
  subscription = google_pubsub_subscription.processamento_video_atualizado.name
  role         = "roles/pubsub.subscriber"
  member       = local.pubsub_service_agent
  project      = var.project_id
}
