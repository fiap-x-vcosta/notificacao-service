locals {
  connection_string = join(";", [
    "Host=127.0.0.1",
    "Port=5432",
    "Database=${local.db_name}",
    "Username=${local.db_user}",
    "Password=${random_password.app.result}",
    "Maximum Pool Size=4",
  ])

  app_config = jsonencode({
    ConnectionStrings__DefaultConnection = local.connection_string
    SendGrid__ApiKey                     = var.sendgrid_api_key
    Email__FromEmail                     = var.email_from_email
    Email__FromName                      = var.email_from_name
    Email__UseStub                       = "false"
  })
}

resource "google_secret_manager_secret" "app_config" {
  secret_id = "notificacao-service-app-config"
  project   = var.project_id

  labels = {
    service = "notificacao-service"
  }

  replication {
    auto {}
  }
}

resource "google_secret_manager_secret_version" "app_config" {
  secret      = google_secret_manager_secret.app_config.id
  secret_data = local.app_config

  depends_on = [google_sql_provision_script.grants]
}
