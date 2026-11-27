# Bolgedeki guncel engine versiyonlarini otomatik bul
data "aws_rds_engine_version" "sqlserver" {
  engine             = "sqlserver-ex"
  preferred_versions = ["16.00.4165.4.v1", "16.00.4140.3.v1", "16.00.4135.4.v1"]
  latest             = true
}

data "aws_rds_engine_version" "postgres" {
  engine             = "postgres"
  preferred_versions = ["16.4", "16.3", "15.8", "15.7"]
  latest             = true
}

# 1. RDS SQL Server Express (IdentityDb + OrderDb ayni instance icinde)
resource "aws_db_instance" "sqlserver" {
  identifier             = "${var.project_name}-sqlserver"
  engine                 = "sqlserver-ex"
  engine_version         = data.aws_rds_engine_version.sqlserver.version
  instance_class         = "db.t3.small"
  allocated_storage      = 20
  storage_type           = "gp3"
  license_model          = "license-included"
  username               = var.db_username
  password               = var.db_password
  db_subnet_group_name   = aws_db_subnet_group.main.name
  vpc_security_group_ids = [aws_security_group.rds.id]
  publicly_accessible    = false
  multi_az               = false
  skip_final_snapshot    = true
  deletion_protection    = false

  tags = {
    Name = "${var.project_name}-sqlserver"
  }
}

# 2. RDS PostgreSQL (Discount.API -> discountdb)
resource "aws_db_instance" "postgres" {
  identifier             = "${var.project_name}-postgres"
  engine                 = "postgres"
  engine_version         = data.aws_rds_engine_version.postgres.version
  instance_class         = "db.t3.micro"
  allocated_storage      = 20
  storage_type           = "gp3"
  db_name                = "discountdb"
  username               = var.db_username
  password               = var.db_password
  db_subnet_group_name   = aws_db_subnet_group.main.name
  vpc_security_group_ids = [aws_security_group.rds.id]
  publicly_accessible    = false
  multi_az               = false
  skip_final_snapshot    = true
  deletion_protection    = false

  tags = {
    Name = "${var.project_name}-postgres"
  }
}
