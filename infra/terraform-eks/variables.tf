variable "aws_region" {
  description = "AWS bolgesi"
  type        = string
  default     = "eu-north-1"
}

variable "project_name" {
  description = "Tum kaynaklar icin onek (prefix)"
  type        = string
  default     = "udemy-eks"
}

variable "vpc_cidr" {
  description = "VPC IP blogu"
  type        = string
  default     = "10.0.0.0/16"
}

variable "eks_version" {
  description = "EKS Kubernetes versiyonu"
  type        = string
  default     = "1.31"
}

variable "node_instance_type" {
  description = "EKS worker node EC2 tipi"
  type        = string
  default     = "t3.medium"
}

variable "node_capacity_type" {
  description = "ON_DEMAND veya SPOT"
  type        = string
  default     = "ON_DEMAND"
}

variable "node_desired_size" {
  description = "Baslangic worker node sayisi"
  type        = number
  default     = 2
}

variable "node_min_size" {
  description = "Minimum worker node sayisi"
  type        = number
  default     = 1
}

variable "node_max_size" {
  description = "Maksimum worker node sayisi"
  type        = number
  default     = 3
}

variable "db_username" {
  description = "RDS SQL Server ve PostgreSQL master kullanici adi (sa veya admin olmamali)"
  type        = string
  default     = "udemyadmin"
}

variable "db_password" {
  description = "RDS master sifresi (en az 8 karakter, buyuk/kucuk harf + rakam icermeli)"
  type        = string
  sensitive   = true
}

variable "mq_username" {
  description = "Amazon MQ RabbitMQ kullanici adi"
  type        = string
  default     = "udemyadmin"
}

variable "mq_password" {
  description = "Amazon MQ RabbitMQ sifresi (en az 12 karakter, / ve = icermemeli)"
  type        = string
  sensitive   = true
}
