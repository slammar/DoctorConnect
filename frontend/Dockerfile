# ── Stage 1: Build (Node 20 Alpine) ──────────────────────────────────────────
FROM node:20-alpine AS build
WORKDIR /app

# Copy lock file first for layer cache efficiency
COPY package.json package-lock.json ./
RUN npm ci --prefer-offline

# Copy source and build for production
COPY . .
RUN npx ng build --configuration production

# ── Stage 2: Runtime (nginx Alpine — minimal attack surface) ─────────────────
FROM nginx:1.26-alpine AS runtime

# Security: run nginx worker as non-root
RUN addgroup -S nginxgroup && adduser -S nginxuser -G nginxgroup \
    && chown -R nginxuser:nginxgroup /usr/share/nginx/html \
                                     /var/cache/nginx \
                                     /var/log/nginx \
                                     /etc/nginx/conf.d \
    && touch /tmp/nginx.pid \
    && chown nginxuser:nginxgroup /tmp/nginx.pid

# Copy Angular build output
COPY --from=build --chown=nginxuser:nginxgroup \
    /app/dist/doctorconnect-ui/ /usr/share/nginx/html/

# Replace default nginx config
COPY --chown=nginxuser:nginxgroup nginx.conf /etc/nginx/nginx.conf

USER nginxuser

EXPOSE 8080

HEALTHCHECK --interval=30s --timeout=5s --start-period=10s --retries=3 \
    CMD wget -qO- http://localhost:8080/health || exit 1

LABEL org.opencontainers.image.title="DoctorConnect UI" \
      org.opencontainers.image.description="Angular 17 frontend for DoctorConnect"
