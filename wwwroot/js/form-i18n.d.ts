interface Window {
  JMI18n: Record<'en' | 'gu' | 'hi', Record<string, string> & {
    uploadError: string;
    uploadSizeError: string;
  }>;
  JMApplyLang: (lang: 'en' | 'gu' | 'hi') => void;
  switchLang: (lang: string) => void;
  clearAllFiles: () => void;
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
