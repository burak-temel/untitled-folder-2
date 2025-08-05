# E-Commerce Hub - Docker Containerization

This directory contains the complete containerization setup for the E-Commerce Hub microservices architecture, including production-ready Docker configurations, monitoring stack, and deployment automation.

## 🏗️ Architecture Overview

### Microservices
- **API Gateway** - Central entry point with routing, authentication, and rate limiting
- **Order Service** - Handles order processing and management
- **Stock Service** - Manages inventory and stock levels
- **Notification Service** - Processes and sends notifications
- **Payment Service** - Handles payment processing

### Infrastructure Services
- **PostgreSQL** - Primary database with separate schemas per service
- **RabbitMQ** - Message broker for inter-service communication
- **Redis** - Caching and session management
- **Nginx** - Load balancer and reverse proxy

### Monitoring & Observability
- **Prometheus** - Metrics collection and alerting
- **Grafana** - Visualization dashboards
- **Loki** - Log aggregation
- **Promtail** - Log collector
- **Jaeger** - Distributed tracing
- **AlertManager** - Alert management and routing

## 📁 Directory Structure

```
docker/
├── configs/                    # Configuration files
│   ├── alertmanager/          # AlertManager configuration
│   ├── grafana/               # Grafana dashboards and datasources
│   ├── loki/                  # Loki configuration
│   ├── nginx/                 # Nginx load balancer configuration
│   ├── pgadmin/               # pgAdmin server configuration
│   ├── prometheus/            # Prometheus configuration and alerts
│   ├── promtail/              # Promtail log collection configuration
│   ├── rabbitmq/              # RabbitMQ configuration and definitions
│   └── redis/                 # Redis configuration
├── scripts/                   # Deployment and management scripts
│   ├── deploy-dev.sh          # Development deployment script
│   ├── deploy-prod.sh         # Production deployment script
│   ├── backup.sh              # Backup script for all data
│   ├── health-check.sh        # Comprehensive health check script
│   └── init-databases.sql     # Database initialization script
├── docker-compose.yml         # Main compose file (production base)
├── docker-compose.override.yml # Development overrides
├── docker-compose.prod.yml    # Production-specific configuration
├── .env.example               # Environment variables template
└── README.md                  # This file
```

## 🚀 Quick Start

### Development Environment

1. **Clone and setup environment:**
   ```bash
   cd docker
   cp .env.example .env
   # Edit .env with your development settings
   ```

2. **Deploy development environment:**
   ```bash
   ./scripts/deploy-dev.sh
   ```

3. **Access services:**
   - Main Application: http://localhost
   - API Gateway: http://localhost:8080
   - Grafana: http://localhost:3000 (admin/admin)
   - pgAdmin: http://localhost:5050
   - RabbitMQ Management: http://localhost:15672

### Production Environment

1. **Setup production environment:**
   ```bash
   cp .env.example .env.prod
   # Configure all production variables in .env.prod
   ```

2. **Deploy to production:**
   ```bash
   ./scripts/deploy-prod.sh
   ```

## 🔧 Configuration

### Environment Variables

Key environment variables (see `.env.example` for complete list):

```bash
# Database
POSTGRES_USER=ecommerce_user
POSTGRES_PASSWORD=your_secure_password

# Message Broker
RABBITMQ_USER=ecommerce_user
RABBITMQ_PASSWORD=your_rabbitmq_password

# Security
JWT_SECRET_KEY=your_jwt_secret_32_chars_minimum

# Monitoring
GRAFANA_ADMIN_USER=admin
GRAFANA_ADMIN_PASSWORD=your_grafana_password
```

### Service Configuration

Each service can be configured through environment variables and configuration files:

- **Nginx**: Load balancer configuration in `configs/nginx/`
- **Prometheus**: Metrics collection rules in `configs/prometheus/`
- **Grafana**: Dashboards and datasources in `configs/grafana/`
- **AlertManager**: Alert routing in `configs/alertmanager/`

## 📊 Monitoring & Observability

### Metrics Collection
- Prometheus scrapes metrics from all services every 15 seconds
- Custom business metrics for orders, payments, and stock levels
- Infrastructure metrics via Node Exporter and cAdvisor

### Logging
- Centralized logging with Loki and Promtail
- Structured JSON logging from all microservices
- Log retention and rotation configured

### Tracing
- Distributed tracing with Jaeger
- End-to-end request tracing across all services
- Performance monitoring and bottleneck identification

### Alerting
- Production-ready alert rules for service health
- Business metric alerts (payment failures, stock levels)
- Multiple notification channels (email, webhooks)

## 🔄 Deployment Strategies

### Development
- Single replica per service
- Direct port exposure for debugging
- Development tools (pgAdmin, Redis Commander, MailHog)
- Hot reload support with volume mounts

### Production
- Multiple replicas for high availability
- Load balancing across service instances
- Resource limits and health checks
- Persistent storage with backup strategies

## 🛡️ Security Features

### Container Security
- Non-root user execution
- Multi-stage Docker builds
- Minimal base images (Alpine)
- Regular security scanning

### Network Security
- Internal Docker networks
- Rate limiting and request throttling
- SSL/TLS termination at load balancer
- Service-to-service authentication

### Data Security
- Encrypted data at rest
- Secure secrets management
- Database connection encryption
- Regular security updates

## 📋 Management Scripts

### Deployment Scripts
```bash
# Development deployment
./scripts/deploy-dev.sh

# Production deployment
./scripts/deploy-prod.sh
```

### Backup & Recovery
```bash
# Create backup
./scripts/backup.sh

# Backup is saved to /backups/backup_TIMESTAMP.tar.gz
```

### Health Monitoring
```bash
# Run comprehensive health check
./scripts/health-check.sh

# For production environment
./scripts/health-check.sh prod
```

## 📈 Scaling Guidelines

### Horizontal Scaling
```bash
# Scale specific service
docker-compose up -d --scale order-service=5

# Production scaling with resource limits
docker-compose -f docker-compose.prod.yml up -d --scale order-service=5
```

### Vertical Scaling
Modify resource limits in compose files:
```yaml
deploy:
  resources:
    limits:
      memory: 2G
      cpus: '1.0'
```

## 🔍 Troubleshooting

### Common Issues

1. **Services not starting:**
   ```bash
   # Check logs
   docker-compose logs [service-name]
   
   # Check resource usage
   docker stats
   ```

2. **Database connection issues:**
   ```bash
   # Test database connectivity
   docker-compose exec postgres pg_isready -U ecommerce_user
   ```

3. **Health check failures:**
   ```bash
   # Run health check script
   ./scripts/health-check.sh
   ```

### Log Analysis
```bash
# View real-time logs
docker-compose logs -f

# Search for errors
docker-compose logs | grep -i error

# Service-specific logs
docker-compose logs order-service
```

## 🔄 Maintenance

### Regular Tasks

1. **Update base images:**
   ```bash
   docker-compose pull
   docker-compose up -d
   ```

2. **Clean up unused resources:**
   ```bash
   docker system prune -f
   docker volume prune -f
   ```

3. **Monitor disk usage:**
   ```bash
   docker system df
   ```

### Backup Strategy
- Automated daily backups at 2 AM
- 30-day retention policy
- Compressed and checksummed backup files
- Database, configuration, and persistent data backup

## 🎯 Performance Optimization

### Resource Allocation
- CPU and memory limits set per service
- Resource reservations for guaranteed allocation
- Health check timeouts optimized for service startup

### Network Optimization
- Service discovery via internal DNS
- Connection pooling and keep-alive
- Load balancing with health checks

### Database Optimization
- Connection pooling
- Separate databases per service
- Index optimization and query tuning

## 📞 Support

### Service URLs (Development)
- Application: http://localhost
- Grafana: http://localhost:3000
- Prometheus: http://localhost:9090
- Jaeger: http://localhost:16686
- pgAdmin: http://localhost:5050
- RabbitMQ: http://localhost:15672

### Useful Commands
```bash
# View all services status
docker-compose ps

# Restart specific service
docker-compose restart [service-name]

# View service logs
docker-compose logs -f [service-name]

# Execute command in container
docker-compose exec [service-name] [command]

# Scale services
docker-compose up -d --scale [service-name]=3
```

## 📝 License

This containerization setup is part of the E-Commerce Hub project. Please refer to the main project license.