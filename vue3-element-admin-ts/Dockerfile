FROM nginx:stable-alpine AS base
WORKDIR /app
EXPOSE 80
EXPOSE 443

FROM node:22.14.0-slim AS build
WORKDIR /src
RUN npm config set registry https://registry.npmmirror.com/ && \
    npm install -g pnpm && \
    pnpm config set registry https://registry.npmmirror.com/

COPY . .
RUN pnpm install
RUN pnpm run build --mode docker

FROM base AS final
WORKDIR /usr/share/nginx/html
COPY --from=build /src/dist .
COPY nginx/default.conf /etc/nginx/conf.d/default.conf
