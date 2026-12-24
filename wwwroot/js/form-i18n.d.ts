export {};

declare global {
  interface BootstrapModalInstance {
    show(): void;
    hide(): void;
  }

  interface BootstrapAlertInstance {
    close(): void;
  }

  interface BootstrapNamespace {
    Modal: new (element: HTMLElement) => BootstrapModalInstance;
    Alert: {
      getOrCreateInstance(element: HTMLElement): BootstrapAlertInstance;
    };
  }

  interface Window {
    JMI18n: Record<'en' | 'gu' | 'hi', Record<string, string> & {
      uploadError: string;
      uploadSizeError: string;
      privacyTitle: string;
      privacyBody: string;
      privacyFooter: string;
    }>;
    JMApplyLang: (lang: 'en' | 'gu' | 'hi') => void;
    switchLang: (lang: string, btn?: Element) => void;
    clearAllFiles: () => void;
    closeLightbox: () => void;
    bootstrap: BootstrapNamespace;
    jQuery: ((selector: string) => {
      fadeOut: (duration: number, complete: () => void) => void;
    }) & {
      post: (
        url: string,
        data: { photoId: number; propertyId: number },
        callback: (result: { success: boolean }) => void
      ) => void;
    };
  }
}
