#!/bin/bash

# E-Commerce Hub Backup Script
# This script creates backups of all persistent data

set -e

# Colors for output
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
NC='\033[0m'

print_status() {
    echo -e "${GREEN}[INFO]${NC} $1"
}

print_warning() {
    echo -e "${YELLOW}[WARNING]${NC} $1"
}

print_error() {
    echo -e "${RED}[ERROR]${NC} $1"
}

# Configuration
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
DOCKER_DIR="$(dirname "$SCRIPT_DIR")"
BACKUP_BASE_DIR="${BACKUP_BASE_DIR:-/backups}"
TIMESTAMP=$(date +%Y%m%d_%H%M%S)
BACKUP_DIR="$BACKUP_BASE_DIR/backup_$TIMESTAMP"

# Check if backup directory exists
if [[ ! -d "$BACKUP_BASE_DIR" ]]; then
    print_status "Creating backup directory: $BACKUP_BASE_DIR"
    sudo mkdir -p "$BACKUP_BASE_DIR"
fi

# Create timestamped backup directory
print_status "Creating backup directory: $BACKUP_DIR"
sudo mkdir -p "$BACKUP_DIR"

cd "$DOCKER_DIR"

# Load environment variables
if [[ -f ".env.prod" ]]; then
    set -a
    source .env.prod
    set +a
    COMPOSE_FILE="docker-compose.prod.yml"
elif [[ -f ".env" ]]; then
    set -a
    source .env
    set +a
    COMPOSE_FILE="docker-compose.yml"
else
    print_warning "No environment file found. Using default values."
    COMPOSE_FILE="docker-compose.yml"
fi

echo -e "${BLUE}================================================${NC}"
echo -e "${BLUE}E-Commerce Hub - Backup Process${NC}"
echo -e "${BLUE}Backup Directory: $BACKUP_DIR${NC}"
echo -e "${BLUE}================================================${NC}"

# Backup PostgreSQL databases
print_status "Backing up PostgreSQL databases..."
if docker-compose -f "$COMPOSE_FILE" ps postgres | grep -q "Up"; then
    # Backup all databases
    docker-compose -f "$COMPOSE_FILE" exec -T postgres pg_dumpall -U "${POSTGRES_USER:-ecommerce_user}" > "$BACKUP_DIR/postgres_all.sql"
    
    # Backup individual service databases
    for db in order_service stock_service notification_service payment_service; do
        print_status "Backing up database: $db"
        docker-compose -f "$COMPOSE_FILE" exec -T postgres pg_dump -U "${POSTGRES_USER:-ecommerce_user}" "$db" > "$BACKUP_DIR/postgres_${db}.sql"
    done
    
    print_status "PostgreSQL backup completed."
else
    print_warning "PostgreSQL container is not running. Skipping database backup."
fi

# Backup Redis data
print_status "Backing up Redis data..."
if docker-compose -f "$COMPOSE_FILE" ps redis | grep -q "Up"; then
    # Create Redis backup
    docker-compose -f "$COMPOSE_FILE" exec -T redis redis-cli --rdb /tmp/dump.rdb
    docker cp $(docker-compose -f "$COMPOSE_FILE" ps -q redis):/tmp/dump.rdb "$BACKUP_DIR/redis_dump.rdb"
    
    # Save Redis configuration
    docker-compose -f "$COMPOSE_FILE" exec -T redis redis-cli CONFIG GET '*' > "$BACKUP_DIR/redis_config.txt"
    
    print_status "Redis backup completed."
else
    print_warning "Redis container is not running. Skipping Redis backup."
fi

# Backup RabbitMQ configuration and data
print_status "Backing up RabbitMQ data..."
if docker-compose -f "$COMPOSE_FILE" ps rabbitmq | grep -q "Up"; then
    # Export RabbitMQ definitions
    docker-compose -f "$COMPOSE_FILE" exec -T rabbitmq rabbitmqctl export_definitions /tmp/rabbitmq_definitions.json
    docker cp $(docker-compose -f "$COMPOSE_FILE" ps -q rabbitmq):/tmp/rabbitmq_definitions.json "$BACKUP_DIR/rabbitmq_definitions.json"
    
    print_status "RabbitMQ backup completed."
else
    print_warning "RabbitMQ container is not running. Skipping RabbitMQ backup."
fi

# Backup Grafana dashboards and configuration
print_status "Backing up Grafana data..."
if docker-compose -f "$COMPOSE_FILE" ps grafana | grep -q "Up"; then
    # Backup Grafana database
    docker cp $(docker-compose -f "$COMPOSE_FILE" ps -q grafana):/var/lib/grafana/grafana.db "$BACKUP_DIR/grafana.db" 2>/dev/null || true
    
    # Backup Grafana configuration
    docker cp $(docker-compose -f "$COMPOSE_FILE" ps -q grafana):/etc/grafana/grafana.ini "$BACKUP_DIR/grafana.ini" 2>/dev/null || true
    
    print_status "Grafana backup completed."
else
    print_warning "Grafana container is not running. Skipping Grafana backup."
fi

# Backup Prometheus data
print_status "Backing up Prometheus data..."
if docker-compose -f "$COMPOSE_FILE" ps prometheus | grep -q "Up"; then
    # Copy Prometheus configuration
    docker cp $(docker-compose -f "$COMPOSE_FILE" ps -q prometheus):/etc/prometheus "$BACKUP_DIR/prometheus_config"
    
    print_status "Prometheus backup completed."
else
    print_warning "Prometheus container is not running. Skipping Prometheus backup."
fi

# Backup SSL certificates and Nginx configuration
print_status "Backing up Nginx configuration..."
cp -r "$DOCKER_DIR/configs/nginx" "$BACKUP_DIR/nginx_config" 2>/dev/null || true

# Backup all configuration files
print_status "Backing up configuration files..."
cp -r "$DOCKER_DIR/configs" "$BACKUP_DIR/configs"
cp "$DOCKER_DIR/docker-compose"*.yml "$BACKUP_DIR/" 2>/dev/null || true
cp "$DOCKER_DIR/.env"* "$BACKUP_DIR/" 2>/dev/null || true

# Create backup metadata
print_status "Creating backup metadata..."
cat > "$BACKUP_DIR/backup_info.txt" << EOF
E-Commerce Hub Backup Information
================================
Backup Date: $(date)
Backup Directory: $BACKUP_DIR
Hostname: $(hostname)
Docker Compose Version: $(docker-compose --version)
Docker Version: $(docker --version)

Services Status at Backup Time:
$(docker-compose -f "$COMPOSE_FILE" ps)

Backup Contents:
- PostgreSQL databases (all + individual service databases)
- Redis data and configuration
- RabbitMQ definitions and configuration
- Grafana database and configuration
- Prometheus configuration
- Nginx configuration and SSL certificates
- All application configuration files
- Docker Compose files and environment files
EOF

# Compress backup
print_status "Compressing backup..."
cd "$BACKUP_BASE_DIR"
tar -czf "backup_${TIMESTAMP}.tar.gz" "backup_${TIMESTAMP}"

# Calculate and save checksums
print_status "Calculating checksums..."
sha256sum "backup_${TIMESTAMP}.tar.gz" > "backup_${TIMESTAMP}.tar.gz.sha256"

# Set proper permissions
sudo chown -R "$(whoami):$(whoami)" "$BACKUP_DIR" "backup_${TIMESTAMP}.tar.gz" "backup_${TIMESTAMP}.tar.gz.sha256"

# Cleanup old backups (keep last 7 days by default)
RETENTION_DAYS=${BACKUP_RETENTION_DAYS:-7}
print_status "Cleaning up backups older than $RETENTION_DAYS days..."
find "$BACKUP_BASE_DIR" -name "backup_*.tar.gz" -type f -mtime +$RETENTION_DAYS -delete 2>/dev/null || true
find "$BACKUP_BASE_DIR" -name "backup_*.tar.gz.sha256" -type f -mtime +$RETENTION_DAYS -delete 2>/dev/null || true
find "$BACKUP_BASE_DIR" -name "backup_*" -type d -mtime +$RETENTION_DAYS -exec rm -rf {} + 2>/dev/null || true

# Display backup summary
BACKUP_SIZE=$(du -sh "backup_${TIMESTAMP}.tar.gz" | cut -f1)

echo -e "\n${GREEN}================================================${NC}"
echo -e "${GREEN}Backup Completed Successfully!${NC}"
echo -e "${GREEN}================================================${NC}"
echo -e "${BLUE}Backup File:${NC} backup_${TIMESTAMP}.tar.gz"
echo -e "${BLUE}Backup Size:${NC} $BACKUP_SIZE"
echo -e "${BLUE}Backup Location:${NC} $BACKUP_BASE_DIR"
echo -e "${BLUE}Checksum File:${NC} backup_${TIMESTAMP}.tar.gz.sha256"

echo -e "\n${YELLOW}To restore from this backup:${NC}"
echo "  ./scripts/restore.sh backup_${TIMESTAMP}.tar.gz"

print_status "Backup process completed!"