output "aws_region" {
  value = var.aws_region
}

output "eks_cluster_name" {
  value = aws_eks_cluster.main.name
}

output "eks_cluster_endpoint" {
  value = aws_eks_cluster.main.endpoint
}

output "kubeconfig_command" {
  description = "EKS'e kubectl ile baglanmak icin calistirilacak komut"
  value       = "aws eks update-kubeconfig --region ${var.aws_region} --name ${aws_eks_cluster.main.name}"
}

output "eks_cluster_security_group_id" {
  value = aws_eks_cluster.main.vpc_config[0].cluster_security_group_id
}

output "rds_sqlserver_endpoint" {
  value = aws_db_instance.sqlserver.address
}

output "rds_postgres_endpoint" {
  value = aws_db_instance.postgres.address
}

output "redis_endpoint" {
  value = aws_elasticache_cluster.redis.cache_nodes[0].address
}

output "rabbitmq_amqps_endpoints" {
  value = aws_mq_broker.rabbitmq.instances[0].endpoints
}

output "rabbitmq_console_url" {
  value = aws_mq_broker.rabbitmq.instances[0].console_url
}

output "s3_photos_bucket" {
  value = aws_s3_bucket.photos.bucket
}
