# EKS Cluster olustugunda AWS otomatik olarak bir "Cluster Security Group" yaratir
# ve tum Managed Node'lar ile VPC CNI pod'larina bu SG'yi atar.
# Asagidaki kurallar RDS, ElastiCache ve Amazon MQ'ya SADECE bu EKS SG'sinden erisim izni verir.

# 1. RDS Security Group (SQL Server 1433 + PostgreSQL 5432)
resource "aws_security_group" "rds" {
  name        = "${var.project_name}-rds-sg"
  description = "Sadece EKS node/podlarindan SQL Server ve PostgreSQL erisimi"
  vpc_id      = aws_vpc.main.id

  ingress {
    description     = "SQL Server from EKS"
    from_port       = 1433
    to_port         = 1433
    protocol        = "tcp"
    security_groups = [aws_eks_cluster.main.vpc_config[0].cluster_security_group_id]
  }

  ingress {
    description     = "PostgreSQL from EKS"
    from_port       = 5432
    to_port         = 5432
    protocol        = "tcp"
    security_groups = [aws_eks_cluster.main.vpc_config[0].cluster_security_group_id]
  }

  egress {
    from_port   = 0
    to_port     = 0
    protocol    = "-1"
    cidr_blocks = ["0.0.0.0/0"]
  }

  tags = {
    Name = "${var.project_name}-rds-sg"
  }
}

# 2. ElastiCache Redis Security Group (6379)
resource "aws_security_group" "redis" {
  name        = "${var.project_name}-redis-sg"
  description = "Sadece EKS node/podlarindan Redis erisimi"
  vpc_id      = aws_vpc.main.id

  ingress {
    description     = "Redis from EKS"
    from_port       = 6379
    to_port         = 6379
    protocol        = "tcp"
    security_groups = [aws_eks_cluster.main.vpc_config[0].cluster_security_group_id]
  }

  egress {
    from_port   = 0
    to_port     = 0
    protocol    = "-1"
    cidr_blocks = ["0.0.0.0/0"]
  }

  tags = {
    Name = "${var.project_name}-redis-sg"
  }
}

# 3. Amazon MQ (RabbitMQ) Security Group (5671 AMQPS + 443 Web Console)
resource "aws_security_group" "mq" {
  name        = "${var.project_name}-mq-sg"
  description = "Sadece EKS node/podlarindan RabbitMQ AMQPS erisimi"
  vpc_id      = aws_vpc.main.id

  ingress {
    description     = "RabbitMQ AMQPS (TLS) from EKS"
    from_port       = 5671
    to_port         = 5671
    protocol        = "tcp"
    security_groups = [aws_eks_cluster.main.vpc_config[0].cluster_security_group_id]
  }

  ingress {
    description     = "RabbitMQ Web Console from EKS"
    from_port       = 443
    to_port         = 443
    protocol        = "tcp"
    security_groups = [aws_eks_cluster.main.vpc_config[0].cluster_security_group_id]
  }

  egress {
    from_port   = 0
    to_port     = 0
    protocol    = "-1"
    cidr_blocks = ["0.0.0.0/0"]
  }

  tags = {
    Name = "${var.project_name}-mq-sg"
  }
}
