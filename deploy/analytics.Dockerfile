# Build context is the repository root. Authenticated API-to-service traffic only.
FROM python:3.13-slim
WORKDIR /app
ENV PYTHONDONTWRITEBYTECODE=1 PYTHONUNBUFFERED=1 MPLBACKEND=Agg MPLCONFIGDIR=/tmp/conflumix-matplotlib
ENV CONFLUMIX_ENVIRONMENT=production OMP_NUM_THREADS=1 OPENBLAS_NUM_THREADS=1 MKL_NUM_THREADS=1
COPY services/analytics/requirements.txt ./requirements.txt
RUN pip install --no-cache-dir -r requirements.txt && useradd --create-home --uid 10001 analytics
COPY services/analytics/src/ ./src/
USER analytics
EXPOSE 10000
CMD ["sh", "-c", "exec uvicorn src.main:app --host 0.0.0.0 --port ${PORT:-10000} --workers 1"]
