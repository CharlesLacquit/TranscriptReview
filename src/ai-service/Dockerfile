FROM python:3.11-slim

WORKDIR /app

# Install system dependencies (including ffmpeg dev headers for av build)
RUN apt-get update && apt-get install -y --no-install-recommends \
    ffmpeg \
    git \
    pkg-config \
    libavformat-dev \
    libavcodec-dev \
    libavdevice-dev \
    libavutil-dev \
    libswscale-dev \
    libswresample-dev \
    libavfilter-dev \
    && rm -rf /var/lib/apt/lists/*

# Install base Python dependencies
COPY requirements.txt .
RUN pip install --no-cache-dir -r requirements.txt

# Install PyTorch 2.6 CPU
RUN pip install --no-cache-dir \
    torch==2.6.0 \
    torchaudio==2.6.0 \
    --index-url https://download.pytorch.org/whl/cpu

# Install pyannote.audio 3.1.1 and matplotlib
RUN pip install --no-cache-dir pyannote.audio==3.1.1 matplotlib

# Install latest whisperx (--no-deps to prevent upgrading torch/pyannote)
RUN pip install --no-cache-dir --no-deps "whisperx @ git+https://github.com/m-bain/whisperX.git@main"

# Install whisperx runtime deps that --no-deps skipped
RUN pip install --no-cache-dir transformers faster-whisper

# Copy application code (main.py patches np.NaN and pyannote Inference for compat)
COPY . .

EXPOSE 8000

CMD ["uvicorn", "main:app", "--host", "0.0.0.0", "--port", "8000"]
