#!/bin/bash

# E-Commerce Hub Health Check Script
# This script performs comprehensive health checks on all services

set -e

# Colors for output
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
NC='\033[0m'

print_status() {
    echo -e "${GREEN}[PASS]${NC} $1"
}

print_warning() {
    echo -e "${YELLOW}[WARN]${NC} $1"
}

print_error() {
    echo -e "${RED}[FAIL]${NC} $1"
}

print_info() {
    echo -e "${BLUE}[INFO]${NC} $1"
}

# Configuration
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
DOCKER_DIR="$(dirname "$SCRIPT_DIR")"
TIMEOUT=10
FAILED_CHECKS=0

cd "$DOCKER_DIR"

# Determine which compose file to use
if [[ -f "docker-compose.prod.yml" ]] && [[ "$1" == "prod" ]]; then
    COMPOSE_FILE="docker-compose.prod.yml"
    print_info "Using production configuration"
else
    COMPOSE_FILE="docker-compose.yml"
    print_info "Using development configuration"
fi

echo -e "${BLUE}================================================${NC}"
echo -e "${BLUE}E-Commerce Hub - Health Check${NC}"
echo -e "${BLUE}================================================${NC}"

# Function to check HTTP endpoint
check_http_endpoint() {
    local name=$1
    local url=$2
    local expected_status=${3:-200}
    
    if curl -s -o /dev/null -w "%{http_code}" --max-time $TIMEOUT "$url" | grep -q "$expected_status"; then
        print_status "$name is responding (HTTP $expected_status)"
        return 0
    else
        print_error "$name is not responding or returned unexpected status"
        ((FAILED_CHECKS++))
        return 1
    fi
}

# Function to check TCP port
check_tcp_port() {
    local name=$1
    local host=$2
    local port=$3
    
    if nc -z -w$TIMEOUT "$host" "$port" 2>/dev/null; then
        print_status "$name TCP port $port is open"
        return 0
    else
        print_error "$name TCP port $port is not reachable"
        ((FAILED_CHECKS++))
        return 1
    fi
}

# Check Docker and Docker Compose
print_info "Checking Docker environment..."
if ! docker info > /dev/null 2>&1; then
    print_error "Docker is not running"
    exit 1
fi

if ! command -v docker-compose > /dev/null 2>&1; then
    print_error "Docker Compose is not installed"
    exit 1
fi

print_status "Docker environment is ready"

# Check if services are running
print_info "Checking service containers..."
SERVICES=$(docker-compose -f "$COMPOSE_FILE" config --services)

for service in $SERVICES; do
    if docker-compose -f "$COMPOSE_FILE" ps "$service" | grep -q "Up"; then
        print_status "$service container is running"
    else
        print_error "$service container is not running"
        ((FAILED_CHECKS++))
    fi
done

# Infrastructure Health Checks
print_info "Checking infrastructure services..."

# PostgreSQL
if docker-compose -f "$COMPOSE_FILE" ps postgres | grep -q "Up"; then
    if docker-compose -f "$COMPOSE_FILE" exec -T postgres pg_isready -U "${POSTGRES_USER:-ecommerce_user}" > /dev/null 2>&1; then
        print_status "PostgreSQL is ready and accepting connections"
    else
        print_error "PostgreSQL is not ready"
        ((FAILED_CHECKS++))
    fi
fi

# Redis
if docker-compose -f "$COMPOSE_FILE" ps redis | grep -q "Up"; then
    if docker-compose -f "$COMPOSE_FILE" exec -T redis redis-cli ping | grep -q "PONG"; then
        print_status "Redis is responding to ping"
    else
        print_error "Redis is not responding"
        ((FAILED_CHECKS++))
    fi
fi

# RabbitMQ
if docker-compose -f "$COMPOSE_FILE" ps rabbitmq | grep -q "Up"; then
    if docker-compose -f "$COMPOSE_FILE" exec -T rabbitmq rabbitmq-diagnostics ping > /dev/null 2>&1; then
        print_status "RabbitMQ is responding to ping"
    else
        print_error "RabbitMQ is not responding"
        ((FAILED_CHECKS++))
    fi
fi

# Microservice Health Checks
print_info "Checking microservice endpoints..."

# Check if we're in development mode (with exposed ports)
if [[ "$COMPOSE_FILE" == "docker-compose.yml" ]] || [[ -f "docker-compose.override.yml" ]]; then
    # Development mode - check direct service ports
    check_http_endpoint "API Gateway" "http://localhost:8080/health"
    check_http_endpoint "Order Service" "http://localhost:8081/health"
    check_http_endpoint "Stock Service" "http://localhost:8082/health"
    check_http_endpoint "Notification Service" "http://localhost:8083/health"
    check_http_endpoint "Payment Service" "http://localhost:8084/health"
else
    # Production mode - check through load balancer
    check_http_endpoint "Load Balancer" "http://localhost/health"
fi

# Monitoring Services Health Checks
print_info "Checking monitoring services..."

# Prometheus
if docker-compose -f "$COMPOSE_FILE" ps prometheus | grep -q "Up"; then
    check_http_endpoint "Prometheus" "http://localhost:9090/-/healthy"
fi

# Grafana
if docker-compose -f "$COMPOSE_FILE" ps grafana | grep -q "Up"; then
    check_http_endpoint "Grafana" "http://localhost:3000/api/health"
fi

# Loki
if docker-compose -f "$COMPOSE_FILE" ps loki | grep -q "Up"; then
    check_http_endpoint "Loki" "http://localhost:3100/ready"
fi

# Jaeger
if docker-compose -f "$COMPOSE_FILE" ps jaeger | grep -q "Up"; then
    check_http_endpoint "Jaeger" "http://localhost:16686/"
fi

# AlertManager
if docker-compose -f "$COMPOSE_FILE" ps alertmanager | grep -q "Up"; then
    check_http_endpoint "AlertManager" "http://localhost:9093/-/healthy"
fi

# Check system resources
print_info "Checking system resources..."

# Docker system info
DOCKER_INFO=$(docker system df --format "table {{.Type}}\t{{.Total}}\t{{.Active}}\t{{.Size}}")
echo -e "${BLUE}Docker System Usage:${NC}"
echo "$DOCKER_INFO"

# Memory usage
MEMORY_USAGE=$(docker stats --no-stream --format "table {{.Container}}\t{{.CPUPerc}}\t{{.MemUsage}}" | head -10)
echo -e "\n${BLUE}Container Resource Usage (Top 10):${NC}"
echo "$MEMORY_USAGE"

# Disk space
DISK_USAGE=$(df -h / | tail -1 | awk '{print $5}' | sed 's/%//')
if [[ $DISK_USAGE -gt 80 ]]; then
    print_warning "Disk usage is high: $DISK_USAGE%"
elif [[ $DISK_USAGE -gt 90 ]]; then
    print_error "Disk usage is critical: $DISK_USAGE%"
    ((FAILED_CHECKS++))
else
    print_status "Disk usage is normal: $DISK_USAGE%"
fi

# Load average
LOAD_AVG=$(uptime | awk '{print $(NF-2)}' | sed 's/,//')
print_info "System load average: $LOAD_AVG"

# Check container logs for errors
print_info "Checking recent container logs for errors..."
RECENT_ERRORS=$(docker-compose -f "$COMPOSE_FILE" logs --tail=100 --since=5m 2>/dev/null | grep -i "error\|exception\|fatal" | wc -l)
if [[ $RECENT_ERRORS -gt 0 ]]; then
    print_warning "Found $RECENT_ERRORS error messages in recent logs"
else
    print_status "No recent error messages found in logs"
fi

# Database connectivity test
print_info "Testing database connectivity..."
if docker-compose -f "$COMPOSE_FILE" ps postgres | grep -q "Up"; then
    for db in order_service stock_service notification_service payment_service; do
        if docker-compose -f "$COMPOSE_FILE" exec -T postgres psql -U "${POSTGRES_USER:-ecommerce_user}" -d "$db" -c "SELECT 1;" > /dev/null 2>&1; then
            print_status "Database $db is accessible"
        else
            print_error "Database $db is not accessible"
            ((FAILED_CHECKS++))
        fi
    done
fi

# Message queue connectivity test
print_info "Testing message queue connectivity..."
if docker-compose -f "$COMPOSE_FILE" ps rabbitmq | grep -q "Up"; then
    QUEUE_COUNT=$(docker-compose -f "$COMPOSE_FILE" exec -T rabbitmq rabbitmqctl list_queues -q 2>/dev/null | wc -l)
    if [[ $QUEUE_COUNT -gt 0 ]]; then
        print_status "RabbitMQ has $QUEUE_COUNT queues configured"
    else
        print_warning "RabbitMQ has no queues configured"
    fi
fi

# Security checks
print_info "Performing security checks..."

# Check for default passwords (basic check)
if grep -r "password" "$DOCKER_DIR/.env"* 2>/dev/null | grep -q "password123\|admin123\|changeme"; then
    print_warning "Default passwords detected in environment files"
fi

# Check SSL certificate expiry (if SSL is configured)
if [[ -f "$DOCKER_DIR/configs/nginx/ssl/cert.pem" ]]; then
    CERT_EXPIRY=$(openssl x509 -enddate -noout -in "$DOCKER_DIR/configs/nginx/ssl/cert.pem" 2>/dev/null | cut -d= -f2)
    if [[ ! -z "$CERT_EXPIRY" ]]; then
        CERT_EXPIRY_EPOCH=$(date -d "$CERT_EXPIRY" +%s)
        CURRENT_EPOCH=$(date +%s)
        DAYS_UNTIL_EXPIRY=$(( (CERT_EXPIRY_EPOCH - CURRENT_EPOCH) / 86400 ))
        
        if [[ $DAYS_UNTIL_EXPIRY -lt 30 ]]; then
            print_warning "SSL certificate expires in $DAYS_UNTIL_EXPIRY days"
        else
            print_status "SSL certificate is valid for $DAYS_UNTIL_EXPIRY days"
        fi
    fi
fi

# Final summary
echo -e "\n${BLUE}================================================${NC}"
echo -e "${BLUE}Health Check Summary${NC}"
echo -e "${BLUE}================================================${NC}"

if [[ $FAILED_CHECKS -eq 0 ]]; then
    echo -e "${GREEN}✓ All health checks passed!${NC}"
    echo -e "${GREEN}System is healthy and ready for operation.${NC}"
    exit 0
else
    echo -e "${RED}✗ $FAILED_CHECKS health check(s) failed!${NC}"
    echo -e "${RED}Please review the failures above and take corrective action.${NC}"
    exit 1
fi